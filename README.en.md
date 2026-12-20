<p align="center"><img src="thumb.png" width="680" alt="HolyArrs for Jellyfin"></p>

# HolyArrs for Jellyfin

[Deutsch](README.md) · [Download](packages/HolyArrs-1.1.0.0.zip) · [Changelog](CHANGELOG.md)

Request missing movies, shows, seasons and episodes from the classic Jellyfin Web search. HolyArrs handles permissions, limits, approval, downloads and imports. This independent community plugin has a German interface and targets Jellyfin Server 12.4.0 and HolyArrs 1.4.11.

## Setup

1. Configure Jellyfin sign-in in HolyArrs. Imported users must first sign in to HolyArrs through Jellyfin to activate the linked account. Otherwise joining can create a second account.
2. Read the [security notes](SECURITY.md) and adapt the [Docker Compose example](docs/docker.md#2-docker-compose-ergänzen). Keep existing volumes, networks and ports. Choose a dedicated static IP for Jellyfin, a stable HTTPS issuer identifier and a free subnet. Only trust the exact Jellyfin container IP. Do not trust a shared proxy or network. Add the internal hostname to the allowed hosts. Recreate affected containers to apply changes.
3. The example enables automatic joining for **all** Jellyfin users. Check the default permissions for new HolyArrs members before enabling it. With joining disabled, only previously linked proxy identities can sign in. Additional two-factor prompts are unsupported.
4. Once this repository is public, add the following URL in Dashboard → Plugins → Repositories and install HolyArrs from the catalog. Alternatively extract the [ZIP](packages/HolyArrs-1.1.0.0.zip) into `/config/plugins/HolyArrs/` in the official Jellyfin container.

   ```text
   https://raw.githubusercontent.com/OnlySecci/HollyArrs-Jellyfin-Plugin/main/manifest.json
   ```

5. Restart Jellyfin. Open the plugin settings, save the HolyArrs base URL and test the connection. The environment variable `HOLYARRS_JELLYFIN_URL` overrides the dashboard value. The test can create account links. Verify the account shown before sending your first request.

## Requesting a title

Reload the server-hosted web client. Type a title in the standard Jellyfin search box. Movies and shows appear together in the **HolyArrs** row. Click **Anfordern** below a poster and choose a quality. Library managers can set a destination folder. Leave the episode field empty for the whole show or enter `1, 2, 3x5` for seasons one and two plus episode five of season three. Click **Anfordern** to submit.

Search terms automatically go to HolyArrs for accounts with request permissions. [Search privacy](SECURITY.md#search-privacy)

Configure HolyArrs to count the relevant Jellyfin libraries as owned. Native TV clients and separately hosted web clients do not automatically receive this integration.

[Contributing](CONTRIBUTING.md) · [GPL v3](LICENSE) · [HolyArrs](https://github.com/HolyArrs/HolyArrs)

This product uses the TMDB API but is not endorsed or certified by TMDB.
