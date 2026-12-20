# Security

Report security issues privately to the maintainer. If GitHub offers **Security → Report a vulnerability**, use that option. Otherwise ask for a private reporting channel without sharing exploit details. Remove passwords, tokens, cookies, IPs, personal data, logs and private paths from public issues.

## Trusted proxy settings

- Trust only the dedicated address of the Jellyfin service. A trusted peer can assert another user's identity. Do not use a shared NAT address or proxy. Strip incoming `Remote-User`, `Remote-Name` and `Remote-Jellyfin-Id` headers at public ingress.
- Use an isolated service network or HTTPS. Keep TLS certificate validation enabled. The configured HolyArrs server receives the user's ID and, when compatible, display name.
- Jellyfin administrators can configure an endpoint and key as a pair. The dashboard never returns the secret. Changing the URL requires supplying a key again. Credentials from Docker are only used with their own environment URL. Protect the owner key. It has admin privileges beyond the two directory GET requests the plugin makes with it. Use a dedicated key and revoke it if exposed. Do not embed credentials in URLs.
- The plugin checks active server links before proxy login, compares the resulting session ID with the expected HolyArrs account and rechecks the directory before every submission. Read-only lookups may reuse the result for 15 seconds. The check and proxy login are separate calls. An incorrect media ID header or a concurrent change can still create an account if joining is enabled. Disable joining after onboarding to enforce this restriction on the HolyArrs server.
- Only authenticated Jellyfin users may search or submit requests. Server API keys are rejected. The client script is public and contains no credentials.
- The plugin keeps the HolyArrs session cookie and CSRF value in server memory for up to 30 minutes per user and endpoint. Signing out of Jellyfin does not revoke that upstream session. Revoke sessions in HolyArrs if necessary.
- The integration cannot complete interactive 2FA challenges. Keep account protections in place.

## Dashboard credentials

Use HTTPS or an isolated trusted network for both connections. The key travels from the administrator’s browser to Jellyfin during setup. Avoid request body logging. ASP.NET Core Data Protection protects the stored URL and key together. Its key ring is on the same persistent Jellyfin volume under `plugins/configurations/HolyArrs`. Anyone with full access to that volume or its backups may recover the secret. Removing saved credentials reactivates Docker settings if present. Revoke compromised keys in HolyArrs.

## Search privacy

Starting with 1.1.0.0, searches in the classic Jellyfin Web search page are automatically sent to HolyArrs after a short typing pause for accounts with request permissions. HolyArrs may use external metadata services. Poster requests go from the browser to the supported HTTPS artwork providers (TMDB, TVmaze or TheTVDB) without a referrer. Inform your users before installing.
