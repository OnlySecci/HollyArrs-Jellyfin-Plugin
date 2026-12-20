<p align="center"><img src="thumb.png" width="680" alt="HolyArrs for Jellyfin"></p>

# HolyArrs for Jellyfin

[Deutsch](README.md) · [Download](packages/HolyArrs-2.0.0.0.zip) · [Changelog](CHANGELOG.md)

Request missing movies, shows, seasons and episodes from the classic Jellyfin Web search. HolyArrs handles permissions, limits, approval, downloads and imports. This independent community plugin has a German interface and targets Jellyfin Server 12.4.0 and HolyArrs 1.4.11.

## Setup

**Breaking change in 2.0** — Configure the server before updating. Requests are blocked until account verification succeeds. The old dashboard URL is ignored.

1. In HolyArrs, select **People → Server account** and link each active person to the correct Jellyfin ID. HolyArrs must be able to list users on the connected Jellyfin server.
2. Create a dedicated HolyArrs owner API key with the `admin` scope. This is a privileged secret. Mount it read-only in Jellyfin, set `HOLYARRS_DIRECTORY_KEY_FILE` to its container path and set `HOLYARRS_JELLYFIN_URL` to the internal base URL. See the [Compose examples](docs/docker.md). Recreate the affected containers and retain their persistent mounts.
3. Read the [security notes](SECURITY.md). Use a dedicated trusted IP, stable issuer and `Remote-Jellyfin-Id` header. Initial proxy association requires joining enabled. After all identities are linked, disable joining for server-enforced prevention of proxy account creation.
4. Add the following URL in Dashboard → Plugins → Repositories and install HolyArrs from the catalog. Alternatively extract the [ZIP](packages/HolyArrs-2.0.0.0.zip) into `/config/plugins/HolyArrs/` in the official Jellyfin container.

   ```text
   https://raw.githubusercontent.com/OnlySecci/HollyArrs-Jellyfin-Plugin/main/manifest.json
   ```

5. Restart Jellyfin, reload the web app and use **Mein Konto prüfen** in the plugin settings. Verify the returned account.

## Requesting a title

Reload the server-hosted web client. Type a title in the standard Jellyfin search box. Movies and shows appear together in the **HolyArrs** row. Click **Anfordern** below a poster and choose a quality if several are allowed. HolyArrs applies personal folders, default quality and automatic dual-copy rules. Leave the episode field empty for the whole show or enter `1, 2, 3x5` for seasons one and two plus episode five of season three. Click **Anfordern** to submit.

Search terms automatically go to HolyArrs for accounts with request permissions. [Search privacy](SECURITY.md#search-privacy)

Configure HolyArrs to count the relevant Jellyfin libraries as owned. Native TV clients and separately hosted web clients do not automatically receive this integration.

[Contributing](CONTRIBUTING.md) · [GPL v3](LICENSE) · [HolyArrs](https://github.com/HolyArrs/HolyArrs)

This product uses the TMDB API but is not endorsed or certified by TMDB.
