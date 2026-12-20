# Jellyfin und HolyArrs im Container

[Übersicht](../README.md) · [English setup](../README.en.md)

## 1. Umstieg von 1.x

Ab 2.0 benötigt Jellyfin zwei Angaben im Container. Die bisher im Dashboard gespeicherte URL wird ignoriert. Solange die Kontoprüfung nicht funktioniert, bleiben Anfragen gesperrt. Die normale Jellyfin-Suche funktioniert weiter.

1. In HolyArrs unter **Personen → Server-Konto** für jedes bestehende, aktive Konto den passenden Jellyfin-Benutzer zuordnen. Das gilt auch für den Besitzer. Kein zweites Konto für denselben Benutzer anlegen. Die in HolyArrs hinterlegte Jellyfin-Verbindung muss die Benutzerliste lesen können.
2. Als HolyArrs-Besitzer einen separaten API-Schlüssel mit dem Bereich `admin` erstellen. Der Schlüssel ist privilegiert. Das Plugin verwendet ihn nur für zwei Lesezugriffe auf `users/media-accounts` und `users`. Gib ihn keinem Benutzer und poste ihn nicht in Logs oder Issues.
3. Den Schlüssel allein in die Datei `holyarrs-directory.key` neben der Compose-Datei schreiben. Nur dem benötigten Benutzer Leserechte geben. Stelle sicher, dass die Jellyfin-Container-UID sie lesen kann. Die Datei schreibgeschützt einbinden und aus der Versionsverwaltung heraushalten.
4. Die folgenden Einträge im vorhandenen Jellyfin-Dienst ergänzen. Bereits vorhandene Volumes und Variablen beibehalten. Die URL an dein internes Netzwerk anpassen.

```yaml
services:
  jellyfin:
    environment:
      HOLYARRS_JELLYFIN_URL: "http://holyarrs:6262"
      HOLYARRS_DIRECTORY_KEY_FILE: "/run/secrets/holyarrs-directory"
    volumes:
      - ./holyarrs-directory.key:/run/secrets/holyarrs-directory:ro
```

Alternativ ist `HOLYARRS_DIRECTORY_KEY` möglich, aber über die Container-Konfiguration einsehbar. Die Datei hat Vorrang. Bei einem URL-Präfix gehört es zur Basisadresse. Keine Zugangsdaten und kein `/api/v1` oder `/downloads` in der Adresse verwenden. Verwende HTTPS oder ein isoliertes internes Netzwerk.

Bei bestehender funktionierender Proxy-Anmeldung die HolyArrs-Einstellungen beibehalten. Im Compose-Projekt mit dem Dienstnamen `jellyfin` die Änderung mit `docker compose up -d --no-deps jellyfin` übernehmen. Vorher prüfen, dass die persistente Konfiguration und die feste Quell-IP erhalten bleiben.

## 2. Docker Compose ergänzen

Nur bei neuer Proxy-Einrichtung erforderlich. Hier ein Beispiel für die zusätzlichen Einstellungen im HolyArrs-Dienst. Passe den Hostnamen und die feste, ausschließlich Jellyfin zugewiesene Quell-IP an. Behalte bereits erlaubte Hostnamen bei. Die HTTPS-Kennung muss stabil bleiben.

```yaml
services:
  holyarrs:
    environment:
      HOLYARRS_ALLOWED_HOSTS: "holyarrs"
      HOLYARRS_FORWARD_AUTH_ENABLED: "true"
      HOLYARRS_FORWARD_AUTH_ISSUER: "https://jellyfin.example.org"
      HOLYARRS_FORWARD_AUTH_TRUSTED_PEERS: "172.30.91.10/32"
      HOLYARRS_FORWARD_AUTH_MEDIA_ID_HEADER: "Remote-Jellyfin-Id"
      HOLYARRS_FORWARD_AUTH_ALLOW_JOIN: "true"
```

Jellyfin muss HolyArrs direkt erreichen können. Keine gemeinsam genutzte Proxy-Adresse und kein gesamtes Subnetz freigeben. Entferne an öffentlichen Eingängen die eingehenden Header `Remote-User`, `Remote-Name` und `Remote-Jellyfin-Id`.

**Erste Verknüpfung** — HolyArrs benötigt für das erstmalige Zuordnen der Proxy-Identität zum bereits verknüpften Konto `ALLOW_JOIN=true` und den exakt angegebenen ID-Header. Die Vorprüfung blockiert unbekannte, inaktive und widersprüchliche Zuordnungen vor dem Login. Prüfung und Login sind getrennte API-Aufrufe. Bei falsch konfiguriertem ID-Header oder gleichzeitig geänderter Zuordnung kann HolyArrs mit aktiviertem Beitritt dennoch ein Konto anlegen. Das Plugin verweigert dann die abweichende Sitzung.

**Strenger Betrieb** — Sobald alle Benutzer einmal über das Plugin angemeldet waren und die Proxy-Verknüpfungen in HolyArrs sichtbar sind, kannst du `HOLYARRS_FORWARD_AUTH_ALLOW_JOIN` auf `"false"` setzen und den HolyArrs-Container neu erstellen. Das verhindert Neuanlagen durch den Proxy auch serverseitig. Neue Proxy-Identitäten können dann nicht mehr automatisch hinzukommen.

## 3. Funktion prüfen

1. Version 2 installieren, Jellyfin neu starten und die Weboberfläche neu laden.
2. Unter **Plugins → HolyArrs → Mein Konto prüfen** auf den angezeigten Namen achten. Bei einem Konflikt keine Konten automatisch zusammenführen oder löschen. Als Besitzer beide Verknüpfungen prüfen.
3. Mit einem Mitglied einen Titel anfordern und in HolyArrs den Antragsteller prüfen. Bei nur einer erlaubten Qualität entfällt die Auswahl. Persönliche Ordner und beide Kopien werden durch HolyArrs bei der Genehmigung berücksichtigt, sofern entsprechend konfiguriert.

| Meldung | Prüfung |
| --- | --- |
| HTTP 401/403 bei Kontoprüfung | Besitzer-Schlüssel, Bereich admin, API-Zugriff vom internen Netz |
| Jellyfin-ID nicht gefunden | In HolyArrs den richtigen aktiven Medienserver mit Zugriff auf die Benutzerliste auswählen |
| Keine Verknüpfung | Personen → Server-Konto, anschließend aktiven Status prüfen |
| Kontokonflikt | Prüfen, ob ein anderes HolyArrs-Konto den betreffenden Jellyfin-Namen trägt |
| HTTP 403 bei Anmeldung | Proxy-IP, ID-Header, Aussteller, Proxy-Verknüpfung und 2FA prüfen |

[HolyArrs-Anmeldung](https://github.com/HolyArrs/HolyArrs/blob/main/docs/users/sign-in.md)
