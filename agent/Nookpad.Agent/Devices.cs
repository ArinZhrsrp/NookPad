using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Nookpad.Agent;

/// <summary>A phone (or browser) that has used the panel with the phone key, as the dashboard lists it.</summary>
public sealed record DeviceInfo(string Id, string Name, string Kind, string Address, DateTimeOffset FirstSeen, DateTimeOffset LastSeen, bool Online);

/// <summary>
/// The devices that use the panel. Every phone shares the one phone key, so a device is told apart by what it sends:
/// the apps send a device id (X-Nookpad-Device, kept only as a hash) and their model; a phone's browser by its
/// address and browser. Kept in devices.json beside config.json; forgetting every phone empties it.
/// A device is online while it streams (the Android app) or asked something in the last 30 seconds.
/// </summary>
public sealed class Devices(string? dir = null)
{
    private sealed record Entry(string Id, string Name, string Kind, string Address, DateTimeOffset FirstSeen, DateTimeOffset LastSeen);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan OnlineFor = TimeSpan.FromSeconds(30), SaveEvery = TimeSpan.FromMinutes(1);
    private readonly string _file = Path.Combine(dir ?? AppPaths.ConfigDir, "devices.json");
    private readonly object _lock = new();
    private readonly ConcurrentDictionary<string, int> _streams = new();
    private Dictionary<string, Entry>? _all;
    private DateTimeOffset _saved = DateTimeOffset.MinValue;

    /// <summary>A device's id, name and kind from its request headers and address.</summary>
    internal static (string Id, string Name, string Kind) Identify(string? deviceId, string? model, string? platform, string? userAgent, string address)
    {
        if (!string.IsNullOrWhiteSpace(deviceId))
        {
            var ios = platform == "ios";
            var name = Clean(model) ?? (ios ? "iPhone" : "Android");
            return ("app:" + Hash(deviceId), name, ios ? "App iOS" : "App Android");
        }
        var ua = userAgent ?? "";
        var device = ua.Contains("iPad") ? "iPad" : ua.Contains("iPhone") ? "iPhone" : ua.Contains("Android") ? "Android"
            : ua.Contains("Macintosh") ? "Mac" : ua.Contains("Windows") ? "Windows" : "Browser";
        var browser = ua.Contains("Edg/") ? "Edge" : ua.Contains("SamsungBrowser") ? "Samsung Internet" : ua.Contains("Firefox") || ua.Contains("FxiOS") ? "Firefox"
            : ua.Contains("Chrome") || ua.Contains("CriOS") ? "Chrome" : ua.Contains("Safari") ? "Safari" : null;
        return ("web:" + Hash(address + "|" + device + "|" + browser), browser is null ? device : $"{device} · {browser}", "Browser");
    }

    private static string? Clean(string? s)
    {
        var t = new string((s ?? "").Where(c => c >= ' ' && c <= '~').ToArray()).Trim();
        return t.Length == 0 ? null : t.Length > 40 ? t[..40] : t;
    }

    private static string Hash(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)))[..16].ToLowerInvariant();

    /// <summary>Notes a request made with the phone key. Returns the device's id (for <see cref="StreamOpened"/>).</summary>
    public string Seen(HttpRequest req, string address)
    {
        var (id, name, kind) = Identify(req.Headers["X-Nookpad-Device"], req.Headers["X-Nookpad-Model"], req.Headers["X-Nookpad-Platform"], req.Headers.UserAgent, address);
        var now = DateTimeOffset.UtcNow;
        lock (_lock)
        {
            var all = Load();
            var isNew = !all.TryGetValue(id, out var old);
            all[id] = new(id, name, kind, address, old?.FirstSeen ?? now, now);
            if (isNew || now - _saved > SaveEvery) Save(all, now);
        }
        return id;
    }

    public void StreamOpened(string id) => _streams.AddOrUpdate(id, 1, (_, n) => n + 1);
    public void StreamClosed(string id) => _streams.AddOrUpdate(id, 0, (_, n) => Math.Max(0, n - 1));

    /// <summary>Every device, the ones online first, then the most recently seen.</summary>
    public IReadOnlyList<DeviceInfo> List()
    {
        var now = DateTimeOffset.UtcNow;
        lock (_lock)
            return Load().Values
                .Select(e => new DeviceInfo(e.Id, e.Name, e.Kind, e.Address, e.FirstSeen, e.LastSeen,
                    now - e.LastSeen < OnlineFor || _streams.TryGetValue(e.Id, out var n) && n > 0))
                .OrderByDescending(d => d.Online).ThenByDescending(d => d.LastSeen).ToList();
    }

    public bool Any() { lock (_lock) return Load().Count > 0; }

    /// <summary>Takes one device off the list (it comes back if it connects again: the phone key is shared).</summary>
    public void Remove(string id) { lock (_lock) { if (Load().Remove(id)) Save(Load(), DateTimeOffset.UtcNow); } }

    public void Clear() { lock (_lock) { Load().Clear(); Save(Load(), DateTimeOffset.UtcNow); } }

    private Dictionary<string, Entry> Load()
    {
        if (_all is not null) return _all;
        try
        {
            if (File.Exists(_file) && JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(_file), Json) is { } list)
                return _all = list.Where(e => e?.Id is not null).GroupBy(e => e.Id).ToDictionary(g => g.Key, g => g.Last());
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { }
        return _all = [];
    }

    private void Save(Dictionary<string, Entry> all, DateTimeOffset now)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            var tmp = _file + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(all.Values.ToList(), Json));
            File.Move(tmp, _file, overwrite: true);
            _saved = now;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
