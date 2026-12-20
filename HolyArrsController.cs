using System.Net.Http.Json;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace Jellyfin.Plugin.HolyArrs;

public record EpisodeSet(int Season, int[] Episodes);
public record Ask(string Kind, string Id, string? Quality, int[]? Seasons, EpisodeSet[]? Episodes,
    [property: JsonPropertyName("library_folder_id")] long LibraryFolderId = 0);

[ApiController, Authorize, Route("HolyArrs")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class HolyArrsController(IMemoryCache cache) : ControllerBase
{
    private static readonly HttpClient Http = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false, UseCookies = false, UseProxy = false,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5)
    }) { Timeout = TimeSpan.FromSeconds(25), MaxResponseContentBufferSize = 4_000_000 };

    private sealed record Session(string Cookie, string Csrf);
    private sealed class Failure(int code, string message) : Exception(message)
    {
        public int Code => code;
    }

    [AllowAnonymous, HttpGet("client.js")]
    public IActionResult Script() => File(typeof(Plugin).Assembly.GetManifestResourceStream(
        "Jellyfin.Plugin.HolyArrs.holyarrs.js")!, "application/javascript");

    [HttpGet("Search")]
    public Task<IActionResult> Search([FromQuery] string kind, [FromQuery] string q)
    {
        if (kind is not ("movie" or "show") || string.IsNullOrWhiteSpace(q) || System.Text.Encoding.UTF8.GetByteCount(q) > 200)
            return Task.FromResult<IActionResult>(BadRequest());
        var path = kind == "movie" ? "titles/lookup" : "shows/lookup";
        return Run(async api => await api(path + "?term=" + Uri.EscapeDataString(q.Trim()), null));
    }

    [HttpGet("Options")]
    public Task<IActionResult> Options() => Run(async api =>
    {
        var me = await api("auth/me", null);
        var permissions = me.GetProperty("perms").EnumerateArray().Select(x => x.GetString()).ToArray();
        var allowed = permissions.Contains("ask") || permissions.Contains("ask_four_k");
        JsonElement? qualities = allowed ? (await api("asks/limit", null)).GetProperty("qualities") : null;
        JsonElement? folders = allowed && permissions.Contains("manage_library")
            ? (await api("library-folders", null)).GetProperty("library_folders") : null;
        return new { allowed, qualities, folders, account = me.GetProperty("name") };
    });

    [HttpPost("Ask"), Consumes("application/json"), RequestSizeLimit(32768)]
    public Task<IActionResult> RequestTitle([FromBody] Ask ask)
    {
        if (ask.Kind is not ("movie" or "show") || string.IsNullOrEmpty(ask.Id)
            || !Regex.IsMatch(ask.Id, ask.Kind == "movie" ? @"^tmdb:[0-9]{1,15}\z" : @"^((tmdb|tvdb|tvmaze):[0-9]{1,15}|imdb:tt[0-9]{1,15})\z")
            || ask.LibraryFolderId < 0 || ask.Quality?.Length > 40
            || (ask.Kind == "movie" && (ask.Seasons?.Length > 0 || ask.Episodes?.Length > 0))
            || ask.Seasons?.Any(x => x < 0) == true
            || ask.Episodes?.Any(x => x is null || x.Season < 0 || x.Episodes is not { Length: > 0 } || x.Episodes.Any(e => e < 1)) == true)
            return Task.FromResult<IActionResult>(BadRequest());
        return Run(async api =>
        {
            var result = await api("asks", ask);
            return new { already = result.TryGetProperty("already", out var flag) && flag.ValueKind == JsonValueKind.True };
        });
    }

    private async Task<IActionResult> Run(Func<Func<string, object?, Task<JsonElement>>, Task<object>> action)
    {
        if (!Guid.TryParse(User.FindFirst("Jellyfin-UserId")?.Value, out var uid) || uid == Guid.Empty
            || User.FindFirst("Jellyfin-IsApiKey")?.Value != "False") return Unauthorized();
        var configured = Environment.GetEnvironmentVariable("HOLYARRS_JELLYFIN_URL");
        var url = (configured ?? Plugin.Instance?.Configuration.ServerUrl)?.Trim();
        var source = configured != null && User.IsInRole("Administrator") ? " (HOLYARRS_JELLYFIN_URL aktiv)" : "";
        if (!Uri.TryCreate(url?.TrimEnd('/') + "/api/v1/", UriKind.Absolute, out var root)
            || root.Scheme is not ("http" or "https") || root.UserInfo + root.Query + root.Fragment != "")
            return StatusCode(503, new { error = "HolyArrs-URL im Plugin einrichten." });
        var key = ("HolyArrs", root, uid);
        var stage = "Anmeldung";
        try
        {
            var session = await cache.GetOrCreateAsync(key, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);
                using var login = new HttpRequestMessage(HttpMethod.Post, new Uri(root, "auth/forward/login"));
                login.Headers.Add("Remote-User", "jf-" + uid.ToString("N"));
                login.Headers.Add("Remote-Jellyfin-Id", uid.ToString("N"));
                if (User.Identity?.Name is { Length: > 0 and <= 200 } name && name.All(c => c >= ' ' && c <= '~' && c != ','))
                    login.Headers.Add("Remote-Name", name);
                login.Headers.Add("Origin", root.GetLeftPart(UriPartial.Authority));
                login.Content = JsonContent.Create(new { });
                using var response = await Http.SendAsync(login, HttpContext.RequestAborted);
                if (!response.IsSuccessStatusCode)
                {
                    var detail = await response.Content.ReadAsStringAsync();
                    var hint = detail switch
                    {
                        _ when detail.Contains("this sign-in method is off", StringComparison.Ordinal) =>
                            "HolyArrs erreichbar. Proxy-Anmeldung deaktiviert. HOLYARRS_FORWARD_AUTH_ENABLED und zugehörige Variablen in HolyArrs einrichten und Container neu erstellen.",
                        _ when detail.Contains("trusted proxy identity required", StringComparison.Ordinal) =>
                            "HolyArrs vertraut dem Absender nicht. HOLYARRS_FORWARD_AUTH_TRUSTED_PEERS muss die feste Quell-IP des Jellyfin-Containers enthalten.",
                        _ when detail.Contains("HOLYARRS_ALLOWED_HOSTS", StringComparison.Ordinal) =>
                            "HolyArrs lehnt den Hostnamen ab. Internen Hostnamen in HOLYARRS_ALLOWED_HOSTS ergänzen.",
                        _ when detail.Contains("this identity is not allowed", StringComparison.Ordinal) =>
                            "HolyArrs lehnt die Identität ab. Aktive Jellyfin-Verknüpfung, MEDIA_ID_HEADER, ALLOW_JOIN und Aussteller prüfen.",
                        _ when (int)response.StatusCode is >= 300 and < 400 => "Weiterleitung. Direkte HolyArrs-Basis-URL verwenden.",
                        _ when response.StatusCode == HttpStatusCode.TooManyRequests => "Zu viele Anmeldeversuche. Bitte später erneut testen.",
                        _ => "HolyArrs-Basis-URL ohne /downloads oder /api/v1 und Proxy-Konfiguration prüfen."
                    };
                    throw new Failure(502, $"HTTP {(int)response.StatusCode} · {hint}");
                }
                var json = await response.Content.ReadFromJsonAsync<JsonElement>();
                if (json.TryGetProperty("two_factor", out var twoFactor) && twoFactor.ValueKind == JsonValueKind.True)
                    throw new Failure(403, "Dieses Konto verlangt eine zusätzliche Zwei-Faktor-Anmeldung. Das Plugin unterstützt diese Abfrage noch nicht.");
                if (!response.Headers.TryGetValues("Set-Cookie", out var cookies))
                    throw new Failure(502, "HolyArrs hat kein Sitzungs-Cookie gesendet.");
                var jar = new CookieContainer();
                foreach (var cookie in cookies) jar.SetCookies(root, cookie);
                var header = jar.GetCookieHeader(root);
                if (header == "" || !json.TryGetProperty("csrf", out var token) || string.IsNullOrEmpty(token.GetString()))
                    throw new Failure(403, "HolyArrs verlangt eine weitere Anmeldung oder HTTPS.");
                return new Session(header, token.GetString()!);
            });

            async Task<JsonElement> Call(string path, object? body)
            {
                stage = path.Split('?')[0];
                using var req = new HttpRequestMessage(body == null ? HttpMethod.Get : HttpMethod.Post, new Uri(root, path));
                req.Headers.Add("Cookie", session!.Cookie);
                if (body != null)
                {
                    req.Headers.Add("Origin", root.GetLeftPart(UriPartial.Authority));
                    req.Headers.Add("X-CSRF-Token", session.Csrf);
                    req.Content = JsonContent.Create(body, body.GetType());
                }
                using var res = await Http.SendAsync(req, HttpContext.RequestAborted);
                if (res.StatusCode == HttpStatusCode.Unauthorized) cache.Remove(key);
                if (!res.IsSuccessStatusCode)
                {
                    var details = await res.Content.ReadAsStringAsync();
                    var message = $"HolyArrs meldet HTTP {(int)res.StatusCode}.";
                    if (details.TrimStart().StartsWith('{') && JsonSerializer.Deserialize<JsonElement>(details).TryGetProperty("error", out var error)
                        && error.ValueKind == JsonValueKind.String && error.GetString() is { Length: > 0 and < 500 } reason) message = reason;
                    throw new Failure((int)res.StatusCode is >= 400 and < 500 ? (int)res.StatusCode : 502, message);
                }
                return await res.Content.ReadFromJsonAsync<JsonElement>();
            }
            return new JsonResult(await action(Call), new JsonSerializerOptions(JsonSerializerDefaults.Web));
        }
        catch (Failure e) { return StatusCode(e.Code, new { error = $"{stage}{source} · {e.Message}" }); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or CookieException or InvalidOperationException or KeyNotFoundException or NotSupportedException)
        {
            var hint = e switch
            {
                TaskCanceledException => "Zeitüberschreitung. Docker-Netzwerk und Port prüfen.",
                HttpRequestException { HttpRequestError: HttpRequestError.NameResolutionError } => "Hostname nicht auflösbar. Gemeinsames Docker-Netz und Dienstnamen prüfen.",
                HttpRequestException { HttpRequestError: HttpRequestError.SecureConnectionError } => "TLS-Verbindung fehlgeschlagen. HTTPS-Adresse und Zertifikat prüfen.",
                HttpRequestException => "Keine HTTP-Verbindung. IP, Port und Erreichbarkeit aus dem Jellyfin-Container prüfen.",
                _ => "Unerwartete Antwort. HolyArrs-Basis-URL ohne /downloads oder /api/v1 und API-Version prüfen."
            };
            return StatusCode(502, new { error = $"{stage}{source} · {hint}" });
        }
    }
}
