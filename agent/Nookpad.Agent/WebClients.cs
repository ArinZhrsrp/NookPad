using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Nookpad.Agent;

/// <summary>
/// The browsers paired with the web app port (an iPhone or iPad in Safari, see <see cref="WebApp"/>). The settings page
/// shows a six-digit code; the web app trades it for a long random key of its own, kept in an HttpOnly cookie. A home
/// screen web app on iOS may not share Safari's cookies, so the code is typed in the web app itself, not in a link.
/// Only a hash of each key is kept, in a file of its own beside the settings (owner-only, like the Wi-Fi certificate):
/// the agent writes it while the settings page is open, and a change to config.json would make that page's next save
/// conflict. Removing a browser (Settings › Phones) ends its key at once.
/// </summary>
public sealed class WebClients
{
    public const long CodeLifetimeMs = 5 * 60_000;
    /// <summary>Wrong codes before the current one is dropped: five guesses at one in a million each.</summary>
    public const int MaxFailures = 5;
    public const int MaxClients = 20;
    /// <summary>__Host-: only over HTTPS, for the whole site, and never shared with another host name.</summary>
    public const string CookieName = "__Host-nookpad";

    public sealed record Client(string Id, string Name, string Hash, long Created);
    private sealed record Saved(List<Client> Clients);

    private readonly string _path;
    private readonly Lock _lock = new();
    private List<Client> _clients;
    private string? _code;
    private long _expiresAt;
    private int _failures;
    private long _attempt;
    private long _claims;

    public WebClients(string path)
    {
        _path = path;
        _clients = Read(path);
    }

    private static List<Client> Read(string path)
    {
        try
        {
            if (!File.Exists(path)) return [];
            AppPaths.RestrictToOwner(path);
            var saved = JsonSerializer.Deserialize<Saved>(File.ReadAllText(path), Json);
            return (saved?.Clients ?? []).Where(c => c is not null && ValidId(c.Id) && c.Hash is { Length: 64 }).Take(MaxClients).ToList();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return []; }
    }

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private void Write()
    {
        var tmp = _path + ".tmp";
        AppPaths.WriteAllTextPrivate(tmp, JsonSerializer.Serialize(new Saved(_clients), Json));
        File.Move(tmp, _path, true);
    }

    /// <summary>How many browsers have paired since the agent started (the settings dialog watches it).</summary>
    public long Claims => Interlocked.Read(ref _claims);

    /// <summary>Starts a new pairing; the previous code stops working.</summary>
    public (string Code, long ExpiresAt, long Attempt) Start(long nowMs)
    {
        lock (_lock)
        {
            _code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
            _expiresAt = nowMs + CodeLifetimeMs;
            _failures = 0;
            return (_code, _expiresAt, ++_attempt);
        }
    }

    /// <summary>Ends a pairing when its dialog closes; a newer one (another attempt) is left alone.</summary>
    public void Cancel(long attempt) { lock (_lock) if (attempt == _attempt) _code = null; }

    /// <summary>
    /// Trades the current code for a new browser key, once; null for a used, expired or wrong code (and after
    /// <see cref="MaxFailures"/> wrong ones, for the right one too), or when <see cref="MaxClients"/> are paired.
    /// </summary>
    public (Client Client, string Token)? Claim(string? code, string name, long nowMs)
    {
        code = new string((code ?? "").Where(c => !char.IsWhiteSpace(c) && c != '-').ToArray());
        lock (_lock)
        {
            if (_code is null || code.Length != 6) { if (_code is not null && ++_failures >= MaxFailures) _code = null; return null; }
            if (nowMs > _expiresAt) { _code = null; return null; }
            if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(code), Encoding.ASCII.GetBytes(_code)))
            {
                if (++_failures >= MaxFailures) _code = null;
                return null;
            }
            _code = null; // one browser per code
            if (_clients.Count >= MaxClients) return null;
            var token = Base64Url(RandomNumberGenerator.GetBytes(32));
            var client = new Client("web" + Convert.ToHexString(RandomNumberGenerator.GetBytes(5)).ToLowerInvariant(), name, Hash(token), nowMs);
            _clients = [.. _clients, client];
            Write();
            Interlocked.Increment(ref _claims);
            return (client, token);
        }
    }

    /// <summary>The browser this key belongs to, or null.</summary>
    public Client? Find(string? token)
    {
        if (string.IsNullOrEmpty(token) || token.Length > 100) return null;
        var hash = Hash(token);
        lock (_lock)
            return _clients.FirstOrDefault(c => CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(c.Hash), Encoding.ASCII.GetBytes(hash)));
    }

    /// <summary>Forgets a browser: its key stops working with the next request.</summary>
    public bool Remove(string id)
    {
        lock (_lock)
        {
            var left = _clients.Where(c => c.Id != id).ToList();
            if (left.Count == _clients.Count) return false;
            _clients = left;
            Write();
            return true;
        }
    }

    public IReadOnlyList<Client> All() { lock (_lock) return _clients; }

    public bool Has(string id) { lock (_lock) return _clients.Any(c => c.Id == id); }

    internal static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    private static string Base64Url(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>The same rule as a phone's device id (PhoneRegistry): letters and digits, up to 32.</summary>
    private static bool ValidId(string? id) => id is { Length: > 0 and <= 32 } && id.All(char.IsAsciiLetterOrDigit);

    /// <summary>The name a new browser gets, from what the web app says it runs on (a fixed set, never free text).</summary>
    public static string NameFor(string? kind) => kind switch
    {
        "iphone" => "iPhone (Safari)",
        "ipad" => "iPad (Safari)",
        "android" => "Android (browser)",
        _ => "Browser",
    };
}
