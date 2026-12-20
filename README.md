<p align="center"><img src="thumb.png" width="680" alt="HolyArrs – Medien in Jellyfin anfordern"></p>

# HolyArrs für Jellyfin

[English](README.en.md) · [Docker einrichten](docs/docker.md) · [Plugin herunterladen](packages/HolyArrs-1.1.0.0.zip) · [Änderungen](CHANGELOG.md)

![Jellyfin 12.4](https://img.shields.io/badge/Jellyfin-12.4-00a4dc)
![HolyArrs 1.4.11](https://img.shields.io/badge/HolyArrs-1.4.11-7855ed)
![Lizenz GPL v3](https://img.shields.io/badge/Lizenz-GPLv3-485465)

Ein Film fehlt in deiner Bibliothek? Gib den Titel in der normalen Jellyfin-Websuche ein. Die Reihe **HolyArrs** zeigt dir Filme und Serien zusammen. Klicke unter dem Poster auf **Anfordern** und bestätige die Auswahl. Die Anfrage geht an dein persönliches HolyArrs-Konto. Dort bleiben die Regeln für Freigaben, Limits und den Import.

Dieses Community-Plugin ist ein unabhängiges Projekt von [OnlySecci](https://github.com/OnlySecci). Es gehört weder zum offiziellen Jellyfin-Katalog noch zum HolyArrs-Team.

## Was du anfordern kannst

| Auswahl | Verhalten |
| --- | --- |
| Film | Bereits vorhandene Filme werden ausgeblendet. Offene Standardanfragen erscheinen als „Angefordert“. |
| Serie | Feld leer lassen für die ganze Serie. Mit `1, 2, 3x5` wählst du Staffel 1 und 2 sowie Folge 5 der dritten Staffel. |
| Qualität | HolyArrs liefert die für das Konto verfügbaren Profile. |
| Zielordner | Mit `manage_library` kannst du passende beschreibbare Bibliotheksordner wählen. Sonst gilt der Standard von HolyArrs. |

Die Suche übermittelt Suchbegriffe nach einer kurzen Tipp-Pause automatisch an HolyArrs, sofern das Konto Anfragen stellen darf. Der Browser lädt Poster direkt von unterstützten Bildanbietern. [Datenschutzhinweise](SECURITY.md#search-privacy)

Der Dialog zeigt vor dem Absenden den HolyArrs-Kontonamen. Kontrolliere ihn beim ersten Versuch. Die Informationen zum Bestand kommen aus HolyArrs. Aktiviere dort die Bestandsprüfung für die gewünschten Jellyfin-Bibliotheken.

## Installation

**Vor der ersten Anfrage** die [Verknüpfung mit HolyArrs](docs/docker.md) einrichten. Bereits importierte Benutzer müssen ihren Zugang zuvor einmal über die Jellyfin-Anmeldung in HolyArrs aktivieren. Andernfalls kann ein zweites Konto entstehen.

1. In Jellyfin **Dashboard → Plugins → Repositories** öffnen und ein Repository namens **HolyArrs** hinzufügen.
2. Diese URL eintragen. Sie funktioniert, sobald das GitHub-Repository öffentlich lesbar ist.

   ```text
   https://raw.githubusercontent.com/OnlySecci/HollyArrs-Jellyfin-Plugin/main/manifest.json
   ```

3. Im Katalog **HolyArrs** installieren und Jellyfin neu starten.
4. Unter **Plugins → HolyArrs** die interne HolyArrs-URL speichern und die Verbindung testen. Beispiel für ein gemeinsames Docker-Netzwerk ist `http://holyarrs:6262`.
5. Jellyfin Web neu laden und die Suche öffnen. Bei Bedarf den Browser-Cache leeren.

**Manuell oder bei privatem Repository** das [Plugin-ZIP](packages/HolyArrs-1.1.0.0.zip) herunterladen. Die DLL im offiziellen Jellyfin-Container unter `/config/plugins/HolyArrs/` ablegen und den Container neu starten. Der Pfad kann bei anderen Images abweichen. Für den manuellen Weg ist kein Installationsskript nötig.

## Kompatibilität

Getestet mit Jellyfin Server 12.4.0, HolyArrs 1.4.11 und .NET 10. Der Suchbutton ist für die klassische, vom Server ausgelieferte Jellyfin-Weboberfläche vorgesehen. Native TV-Apps, separat gehostete Webclients und alternative Oberflächen wie Jellyfin Vue erhalten ihn nicht automatisch. Zusätzliche Zwei-Faktor-Abfragen von HolyArrs werden aktuell nicht unterstützt.

Die Anmeldung nutzt die Jellyfin-ID und einen vertrauenswürdigen Proxy. Ein gemeinsamer Admin-Schlüssel ist nicht erforderlich. Lies vorab die [Sicherheitshinweise](SECURITY.md).

## Entwicklung und Hilfe

- [Lokaler Build und Tests](CONTRIBUTING.md)
- [Fehler melden](https://github.com/OnlySecci/HollyArrs-Jellyfin-Plugin/issues/new/choose)
- [Jellyfin-Plugin-Vorlage](https://github.com/jellyfin/jellyfin-plugin-template) · [HolyArrs-Quellcode](https://github.com/HolyArrs/HolyArrs)
- [GPL v3](LICENSE)

Metadaten können von TMDB stammen. This product uses the TMDB API but is not endorsed or certified by TMDB.
