<p align="center"><img src="thumb.png" width="680" alt="HolyArrs for Jellyfin"></p>

# HolyArrs for Jellyfin

[Deutsch](README.md) · [Download](packages/HolyArrs-2.1.0.0.zip) · [Changelog](CHANGELOG.md)

Request missing movies, shows, seasons and episodes from the classic Jellyfin Web search. HolyArrs handles permissions, limits, approval, downloads and imports. This independent community plugin has a German interface and targets Jellyfin Server 12.4.0 and HolyArrs 1.4.11.

## Setup

**Version 2.1** lets Jellyfin administrators save the URL and API key in the plugin dashboard. Existing container settings still work.

1. In HolyArrs, select **People → Server account** and link each active person to the correct Jellyfin ID. HolyArrs must be able to list users on the connected Jellyfin server.
2. Create a dedicated HolyArrs owner API key with the `admin` scope. Protect the key and use a trusted connection. The plugin only uses it for directory checks.
3. Read the [security notes](SECURITY.md). Use a dedicated trusted IP, stable issuer and `Remote-Jellyfin-Id` header. Initial proxy association requires joining enabled. After all identities are linked, disable joining for server-enforced prevention of proxy account creation.
4. Add the following URL in Dashboard → Plugins → Repositories and install HolyArrs from the catalog. Alternatively extract the [ZIP](packages/HolyArrs-2.1.0.0.zip) into `/config/plugins/HolyArrs/` in the official Jellyfin container.

   ```text
   https://raw.githubusercontent.com/OnlySecci/HollyArrs-Jellyfin-Plugin/main/manifest.json
   ```

5. Restart Jellyfin and reload the web app. Open **Dashboard → Plugins → HolyArrs**, enter your HolyArrs base URL and API key, then click **Prüfen und speichern**. Use **Gespeicherte Verbindung und mein Konto prüfen** to verify the account.
6. Dashboard credentials override Docker settings. Removing them restores the environment configuration. Changing the URL requires entering a key again. Protect the persistent Jellyfin volume and its backups because the data protection key ring lives there too.

## Requesting a title

Reload the server-hosted web client. Type a title in the standard Jellyfin search box. Movies and shows appear together in the **HolyArrs** row. Click **Anfordern** below a poster and choose a quality if several are allowed. HolyArrs applies personal folders, default quality and automatic dual-copy rules. Leave the episode field empty for the whole show or enter `1, 2, 3x5` for seasons one and two plus episode five of season three. Click **Anfordern** to submit.

Search terms automatically go to HolyArrs for accounts with request permissions. [Search privacy](SECURITY.md#search-privacy)

Configure HolyArrs to count the relevant Jellyfin libraries as owned. Native TV clients and separately hosted web clients do not automatically receive this integration.

[Contributing](CONTRIBUTING.md) · [GPL v3](LICENSE) · [HolyArrs](https://github.com/HolyArrs/HolyArrs)

This product uses the TMDB API but is not endorsed or certified by TMDB.
