# Jellyfin und HolyArrs im Container

[Zurück zur Übersicht](../README.md) · [English setup](../README.en.md)

Jellyfin übermittelt die ID des angemeldeten Benutzers an HolyArrs. HolyArrs muss der Quelladresse des Jellyfin-Containers vertrauen. Jeder Dienst, der unter dieser Adresse Anfragen stellen kann, könnte Benutzeridentitäten angeben. Verwende eine feste, ausschließlich Jellyfin zugewiesene IP in einem privaten Netzwerk. Bei gemeinsamem NAT, Host-Netzwerk oder einem vorgeschalteten Proxy mit geteilter IP ist dieses Beispiel ungeeignet.

## 1. Benutzer vorbereiten

Jellyfin in HolyArrs als Anmeldemethode einrichten. Importierte Benutzer melden sich einmal direkt über **Jellyfin** bei HolyArrs an. Prüfe, ob das richtige aktive Konto mit der Jellyfin-ID verknüpft ist. Das gilt auch für das Konto, mit dem du die Verbindung testest.

Die Einstellung `ALLOW_JOIN=true` erlaubt auch neuen Jellyfin-Benutzern, ein HolyArrs-Mitgliedskonto anzulegen. Prüfe vorab die Standardrechte für neue Mitglieder. Wenn das nicht erwünscht ist, diese Konfiguration nicht übernehmen. Bei deaktiviertem Beitritt funktionieren nur bestehende Proxy-Verknüpfungen. Ein bereits anderweitig verwendeter Proxy-Issuer kann zu Konflikten führen.

## 2. Docker Compose ergänzen

Der folgende Ausschnitt zeigt ausschließlich die ergänzenden Einstellungen für zwei bestehende Dienste. Behalte deine Images, Ports, Volumes und bisherigen Netzwerke bei. Passe Dienstnamen, freie Adressen und den HTTPS-Namen des Ausstellers an. Der Aussteller ist eine stabile Kennung. Das Beispiel verwendet ein privates Netzwerk zwischen den Diensten. Für Metadaten braucht HolyArrs weiterhin sein bestehendes Netzwerk mit Internetzugang.

```yaml
services:
  jellyfin:
    networks:
      default: {}
      requests:
        ipv4_address: 172.30.91.10
    environment:
      HOLYARRS_JELLYFIN_URL: "http://holyarrs-intern:6262"

  holyarrs:
    networks:
      default: {}
      requests:
        aliases: [holyarrs-intern]
    environment:
      HOLYARRS_ALLOWED_HOSTS: "holyarrs-intern"
      HOLYARRS_FORWARD_AUTH_ENABLED: "true"
      HOLYARRS_FORWARD_AUTH_ISSUER: "https://jellyfin.example.org"
      HOLYARRS_FORWARD_AUTH_TRUSTED_PEERS: "172.30.91.10/32"
      HOLYARRS_FORWARD_AUTH_MEDIA_ID_HEADER: "Remote-Jellyfin-Id"
      HOLYARRS_FORWARD_AUTH_ALLOW_JOIN: "true"

networks:
  requests:
    internal: true
    ipam:
      config:
        - subnet: 172.30.91.0/24
```

Ergänze vorhandene erlaubte Hostnamen um den Alias. Die Umgebungsvariable im Jellyfin-Dienst hat Vorrang vor der URL im Dashboard. Lasse sie weg, wenn du die Adresse dort konfigurieren möchtest. Bei einem URL-Präfix gehört es zur Adresse, z. B. `https://media.example.org/holyarrs`. Der API-Pfad wird automatisch ergänzt.

Übernimm die geänderten Einstellungen durch Neuerstellen der betroffenen Container mit deiner gewohnten Compose-Verwaltung. Bei externen oder gemeinsam genutzten Netzen ist eine abgesicherte direkte Verbindung erforderlich. Öffentliche Proxys müssen eingehende Identitätsheader entfernen. Niemals das gesamte Docker-Netz als vertrauenswürdig eintragen.

## 3. Funktion prüfen

1. Plugin installieren, Jellyfin neu starten und die gespeicherte Verbindung im Plugin prüfen. Der Test kann eine Kontoverknüpfung auslösen.
2. Den angezeigten Namen mit HolyArrs vergleichen. Bei abweichendem Konto vor der ersten Anfrage die Zuordnung in HolyArrs prüfen.
3. Mit einem normalen Konto in Jellyfin Web einen fehlenden Film suchen. Nach der Anforderung in HolyArrs den Antragsteller kontrollieren.

| Problem | Prüfung |
| --- | --- |
| Der Button fehlt | Klassische Websuche im vom Server gelieferten Client öffnen, Browser-Cache leeren, Plugin-Status und Version prüfen. |
| 403 bei der Anmeldung | Quell-IP, erlaubten Hostnamen, aktiviertes Konto, Proxy-Issuer und 2FA prüfen. |
| Kein Zielordner | HolyArrs-Recht `manage_library`, Medientyp und Schreibbarkeit des Ordners prüfen. |
| Verbindungsfehler | Docker-DNS und Port aus dem Jellyfin-Container prüfen. `localhost` verweist dort auf Jellyfin selbst. |
| 401 nach Ablauf | Suche neu öffnen. Fehlgeschlagene Schreibzugriffe werden nicht automatisch wiederholt. |

Weitere Hinweise stehen in der [HolyArrs-Dokumentation zur Anmeldung](https://github.com/HolyArrs/HolyArrs/blob/main/docs/users/sign-in.md).
