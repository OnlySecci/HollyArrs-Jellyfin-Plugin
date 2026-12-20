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
        var url = Environment.GetEnvironmentVariable("HOLYARRS_JELLYFIN_URL") ?? Plugin.Instance?.Configuration.ServerUrl;
        if (!Uri.TryCreate(url?.TrimEnd('/') + "/api/v1/", UriKind.Absolute, out var root)
            || root.Scheme is not ("http" or "https") || root.UserInfo + root.Query + root.Fragment != "")
            return StatusCode(503, new { error = "HolyArrs-URL im Plugin einrichten." });
        var key = ("HolyArrs", root, uid);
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
                if (!response.IsSuccessStatusCode || !response.Headers.TryGetValues("Set-Cookie", out var cookies))
                    throw new Failure(403, $"HolyArrs-Anmeldung fehlgeschlagen ({(int)response.StatusCode}). Proxy, Kontoverknüpfung und 2FA prüfen.");
                var jar = new CookieContainer();
                foreach (var cookie in cookies) jar.SetCookies(root, cookie);
                var header = jar.GetCookieHeader(root);
                var json = await response.Content.ReadFromJsonAsync<JsonElement>();
                if (header == "" || !json.TryGetProperty("csrf", out var token) || string.IsNullOrEmpty(token.GetString()))
                    throw new Failure(403, "HolyArrs verlangt eine weitere Anmeldung oder HTTPS.");
                return new Session(header, token.GetString()!);
            });

            async Task<JsonElement> Call(string path, object? body)
            {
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
        catch (Failure e) { return StatusCode(e.Code, new { error = e.Message }); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or CookieException or InvalidOperationException or KeyNotFoundException or NotSupportedException)
        {
            return StatusCode(502, new { error = "HolyArrs nicht erreichbar oder unerwartete API-Antwort. Verbindung und Version prüfen." });
        }
    }
}
