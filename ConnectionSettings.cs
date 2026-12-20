using System.Security.Cryptography;
using System.Text.Json;
using MediaBrowser.Common.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.HolyArrs;

public sealed class ConnectionInput
{
    public string? Url { get; set; }
    public string? ApiKey { get; set; }
}

// Keep credentials outside the generic Jellyfin configuration API. Protect both
// values together so an existing key can never be forwarded to a changed URL.
internal sealed class ConnectionStore(string directory)
{
    private readonly string _file = Path.Combine(directory, "connection.dat");
    private readonly object _lock = new();
    private IDataProtector? _protector;
    private Guid _revision = Guid.NewGuid();

    private IDataProtector Protector()
    {
        if (_protector != null) return _protector;
        var folder = Directory.CreateDirectory(directory);
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        return _protector = DataProtectionProvider.Create(folder).CreateProtector("Jellyfin.Plugin.HolyArrs.Connection.v1");
    }

    public (string? Url, string? ApiKey, Guid Revision) Read()
    {
        lock (_lock)
        {
            if (!File.Exists(_file))
                return (Environment.GetEnvironmentVariable("HOLYARRS_JELLYFIN_URL"), null, _revision);
            var pair = JsonSerializer.Deserialize<ConnectionInput>(Protector().Unprotect(File.ReadAllText(_file)));
            if (string.IsNullOrEmpty(pair?.ApiKey) || string.IsNullOrEmpty(pair.Url))
                throw new InvalidDataException();
            return (pair.Url, pair.ApiKey, _revision);
        }
    }

    public void Write(ConnectionInput? input)
    {
        lock (_lock)
        {
            if (input == null)
            {
                if (File.Exists(_file)) File.Delete(_file);
            }
            else
            {
                var data = Protector().Protect(JsonSerializer.Serialize(input));
                var temp = _file + ".tmp";
                try
                {
                    File.WriteAllText(temp, data);
                    File.Move(temp, _file, true);
                }
                finally { if (File.Exists(temp)) File.Delete(temp); }
            }
            _revision = Guid.NewGuid();
        }
    }
}

public sealed partial class HolyArrsController
{
    private static ConnectionStore Store => Plugin.Instance!.Connections;
    private static bool StorageError(Exception e) => e is IOException or UnauthorizedAccessException
        or CryptographicException or JsonException or InvalidDataException;
    private IActionResult StorageFailure() => StatusCode(503, new { error =
        "Plugin-Speicher nicht verfügbar. Schreibrechte und Schlüsseldateien prüfen oder URL und API-Schlüssel erneut speichern." });

    private static Uri? BaseUrl(string? input)
    {
        if (!Uri.TryCreate(input?.Trim(), UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https") || uri.Host.Length == 0
            || uri.UserInfo + uri.Query + uri.Fragment != "") return null;
        return new Uri(uri.AbsoluteUri.TrimEnd('/') + "/");
    }

    [Authorize(Policy = Policies.RequiresElevation), HttpGet("Settings")]
    public IActionResult GetSettings()
    {
        try
        {
            var config = Store.Read();
            var environment = !string.IsNullOrWhiteSpace(config.Url) &&
                (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("HOLYARRS_DIRECTORY_KEY_FILE")) ||
                 !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("HOLYARRS_DIRECTORY_KEY")));
            var url = BaseUrl(config.Url ?? Plugin.Instance?.Configuration.ServerUrl)?.AbsoluteUri.TrimEnd('/');
            return new JsonResult(new { url, saved = config.ApiKey != null, environment = config.ApiKey == null && environment });
        }
        catch (Exception e) when (StorageError(e)) { return StorageFailure(); }
    }

    [Authorize(Policy = Policies.RequiresElevation), HttpPost("Settings"), Consumes("application/json"), RequestSizeLimit(8192)]
    public async Task<IActionResult> SaveSettings([FromBody] ConnectionInput input)
    {
        var url = BaseUrl(input.Url);
        if (url == null) return BadRequest(new { error = "HolyArrs-Basis-URL ohne Zugangsdaten, Abfrage oder Fragment eingeben." });
        var secret = input.ApiKey?.Trim();
        try
        {
            if (string.IsNullOrEmpty(secret))
            {
                var current = Store.Read();
                if (current.ApiKey == null || BaseUrl(current.Url) != url)
                    return BadRequest(new { error = "Für diese URL bitte den API-Schlüssel eingeben." });
                return GetSettings();
            }
            if (secret.Any(c => c < 33 || c > 126))
                return BadRequest(new { error = "API-Schlüssel enthält ungültige Zeichen." });
            var root = new Uri(url, "api/v1/");
            foreach (var route in new[] { "users/media-accounts", "users" })
            {
                var response = await ReadDirectory(root, route, secret);
                var field = route == "users" ? "users" : "servers";
                if (!response.TryGetProperty(field, out var list) || list.ValueKind != JsonValueKind.Array)
                    return BadRequest(new { error = "Unerwartete HolyArrs-Antwort. Basis-URL prüfen." });
            }
            Store.Write(new ConnectionInput { Url = url.AbsoluteUri, ApiKey = secret });
            return GetSettings();
        }
        catch (Failure e) { return StatusCode(e.Code, new { error = e.Message }); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or NotSupportedException or InvalidOperationException or JsonException)
        {
            return StatusCode(502, new { error = "HolyArrs nicht erreichbar oder unerwartete Antwort. URL und Port prüfen." });
        }
        catch (Exception e) when (StorageError(e)) { return StorageFailure(); }
    }

    [Authorize(Policy = Policies.RequiresElevation), HttpDelete("Settings")]
    public IActionResult ClearSettings()
    {
        try { Store.Write(null); return GetSettings(); }
        catch (Exception e) when (StorageError(e)) { return StorageFailure(); }
    }
}
