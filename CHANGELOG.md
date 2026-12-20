# Changelog

## 2.1.0.0

- Configure and validate the base URL and owner API key directly in the Jellyfin administrator dashboard.
- Protect stored credentials, require a new key on URL changes and keep Docker settings as a fallback.

## 2.0.0.0

- **Migration required** before upgrading. Set HOLYARRS_JELLYFIN_URL and mount a dedicated HolyArrs owner key for directory checks. See [Docker setup](docs/docker.md).
- Verify active Jellyfin links before login and reject conflicting or mismatched accounts.
- Hide single-choice quality controls and delegate default quality, folders and both copies to HolyArrs.

## 1.1.0.0

- Display movie and TV posters in a dedicated HolyArrs row inside the regular Jellyfin Web search.
- Remove the second search field. Open request options directly from a result.
- Cancel obsolete searches and keep the native result rows intact.

## 1.0.0.1

- Show the failed API step and distinguish disabled forward authentication, proxy trust, host restrictions, 2FA and network errors.

## 1.0.0.0

- Added movie and TV lookup in classic Jellyfin Web search.
- Added whole-show, season and episode requests, quality choices and permission-based destination folders.
- Added account linking through HolyArrs trusted proxy sign-in with the Jellyfin user ID.
- Added a configuration page, connection check and a self-hosted Jellyfin catalog manifest.

Tested locally with Jellyfin 12.4.0 and HolyArrs 1.4.11. The interface is currently in German.
