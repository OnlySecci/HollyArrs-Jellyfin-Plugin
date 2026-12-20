using System.Net.Http.Json;
using System.Text.Json;

namespace Jellyfin.Plugin.HolyArrs;

public sealed partial class HolyArrsController
{
    // The directory credential is isolated from all user operations, including auth/me.
    // Only a deployment-pinned origin can receive it, never a URL set in the web UI.
    private async Task<long> VerifyLink(Uri root, Guid uid)
    {
        var path = Environment.GetEnvironmentVariable("HOLYARRS_DIRECTORY_KEY_FILE");
        var secret = Environment.GetEnvironmentVariable("HOLYARRS_DIRECTORY_KEY");
        if (!string.IsNullOrWhiteSpace(path))
        {
            try { secret = await System.IO.File.ReadAllTextAsync(path, HttpContext.RequestAborted); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                throw new Failure(503, "Schlüsseldatei im Jellyfin-Container nicht lesbar.");
            }
        }
        secret = secret?.Trim();
        if (string.IsNullOrEmpty(secret) || secret.Any(c => c < 33 || c > 126))
            throw new Failure(503, "HOLYARRS_DIRECTORY_KEY_FILE oder HOLYARRS_DIRECTORY_KEY für die Kontoprüfung im Jellyfin-Container einrichten.");

        async Task<JsonElement> ReadDirectory(string route)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(root, route));
            request.Headers.Add("X-Api-Key", secret);
            using var response = await Http.SendAsync(request, HttpContext.RequestAborted);
            if (!response.IsSuccessStatusCode)
                throw new Failure(503, $"HolyArrs-Kontoprüfung fehlgeschlagen (HTTP {(int)response.StatusCode}). Besitzer-Schlüssel mit admin-Bereich und interne URL prüfen.");
            return await response.Content.ReadFromJsonAsync<JsonElement>(HttpContext.RequestAborted);
        }

        var servers = (await ReadDirectory("users/media-accounts")).GetProperty("servers");
        long? linked = null;
        bool found = false;
        foreach (var server in servers.EnumerateArray())
        {
            if (server.GetProperty("kind").GetString() != "jellyfin") continue;
            if (server.TryGetProperty("error", out var error) && !string.IsNullOrEmpty(error.GetString()))
                throw new Failure(503, "HolyArrs kann die Jellyfin-Konten nicht abrufen. Medienserver-Verbindung prüfen.");
            foreach (var entry in server.GetProperty("accounts").EnumerateArray())
            {
                if (!Guid.TryParse(entry.GetProperty("id").GetString(), out var id) || id != uid) continue;
                if (found) throw new Failure(409, "Jellyfin-ID auf mehreren Servern gefunden. Zuordnung in HolyArrs prüfen.");
                found = true;
                if (entry.TryGetProperty("taken_by", out var owner)) linked = owner.GetInt64();
            }
        }
        if (!found) throw new Failure(409, "Jellyfin-ID nicht gefunden. In HolyArrs den richtigen Jellyfin-Medienserver verbinden und aktivieren.");
        if (linked is not > 0) throw new Failure(409, "Keine Verknüpfung. In HolyArrs unter Personen → Server-Konto das bestehende Konto mit Jellyfin verbinden.");

        var users = (await ReadDirectory("users")).GetProperty("users");
        bool active = false;
        foreach (var person in users.EnumerateArray())
        {
            if (person.GetProperty("id").GetInt64() == linked)
            {
                active = person.GetProperty("state").GetString() == "active"
                    && person.GetProperty("links").EnumerateArray().Any(x => x.GetProperty("provider").GetString() == "jellyfin");
            }
            else if (string.Equals(person.GetProperty("name").GetString(), User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
            {
                // A different HolyArrs account has this Jellyfin name. Never switch by name.
                throw new Failure(409, "Kontokonflikt. Ein anderes HolyArrs-Konto trägt deinen Jellyfin-Namen. Bitte Server-Konto und Proxy-Verknüpfung prüfen lassen.");
            }
        }
        if (!active) throw new Failure(403, "HolyArrs-Konto inaktiv oder nicht mehr verknüpft. Unter Personen aktivieren und das Server-Konto prüfen.");
        return linked.Value;
    }
}
