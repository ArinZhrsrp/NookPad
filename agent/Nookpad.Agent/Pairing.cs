using System.Security.Cryptography;
using System.Text;
using QRCoder;

namespace Nookpad.Agent;

/// <summary>
/// Pairing a phone over Wi-Fi without USB. The settings page asks for a one-time code and shows a QR code with a
/// pairing link: the computer's name, addresses, Wi-Fi port, the TLS certificate fingerprint and the code. The phone
/// opens the link, pins the certificate from the fingerprint, and trades the code for the Wi-Fi key over TLS
/// (<c>POST /api/pair/claim</c>). The key itself is never in the QR code; a code works once, for a few minutes.
/// <para>
/// The same pairing also has a six-digit code for typing in the app (Enter code) when the QR code cannot be scanned. It
/// carries no fingerprint, so the app learns the certificate on its first connection and the user compares its check
/// code with the one on this computer before the app sends the code. Either code uses up both. Six digits can be
/// guessed, so wrong six-digit codes are counted for everyone together and <see cref="MaxShortFailures"/> of them
/// drop it (the QR code keeps working: its 128 bits are not at risk).
/// </para>
/// </summary>
public sealed class PairingCodes
{
    public const long LifetimeMs = 5 * 60_000;
    /// <summary>Wrong codes before the current one is dropped (a code has 128 random bits; this only stops noise).</summary>
    public const int MaxFailures = 10;
    /// <summary>Wrong six-digit codes, from any phone, before it is dropped: five guesses at one in a million each.</summary>
    public const int MaxShortFailures = 5;

    /// <summary>What a claim came to; anything but <see cref="Paired"/> is refused with 403 and this as its reason.</summary>
    public enum ClaimResult { Paired, Wrong, Expired, TooManyTries }

    private readonly Lock _lock = new();
    private byte[]? _code;
    private string? _short;
    private bool _shortLocked; // dropped after too many wrong six-digit codes, until the next Start
    private long _expiresAt;
    private int _failures;
    private int _shortFailures;
    private long _claims;
    private long _attempt; // numbers each Start, so a late cancel from an old dialog cannot end a newer pairing

    /// <summary>How many phones have paired with a code since the agent started (the settings page watches it).</summary>
    public long Claims => Interlocked.Read(ref _claims);

    /// <summary>True when wrong guesses used up the current six-digit code (the settings dialog says so).</summary>
    public bool ShortLocked { get { lock (_lock) return _shortLocked; } }

    /// <summary>Starts a new pairing; the previous codes stop working.</summary>
    public (string Code, string ShortCode, long ExpiresAt, long Attempt) Start(long nowMs)
    {
        var bytes = RandomNumberGenerator.GetBytes(16);
        var code = Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var shortCode = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
        lock (_lock)
        {
            _code = Encoding.UTF8.GetBytes(code);
            _short = shortCode;
            _shortLocked = false;
            _expiresAt = nowMs + LifetimeMs;
            _failures = 0;
            _shortFailures = 0;
            return (code, shortCode, _expiresAt, ++_attempt);
        }
    }

    /// <summary>Ends a pairing when its dialog closes; a newer pairing (another attempt) is left alone.</summary>
    public void Cancel(long attempt) { lock (_lock) if (attempt == _attempt) { _code = null; _short = null; } }

    /// <summary>True once for the current, unexpired code; a used, expired or wrong code returns false.</summary>
    public bool Claim(string? code, long nowMs) => TryClaim(code, nowMs) == ClaimResult.Paired;

    /// <summary>
    /// Claims with either code: six digits (spaces and dashes allowed, as the app may group them) are the typed code,
    /// anything else the QR code's. Claiming one ends both, so a pairing gives the key to one phone only.
    /// </summary>
    public ClaimResult TryClaim(string? code, long nowMs)
    {
        if (string.IsNullOrEmpty(code)) return ClaimResult.Wrong;
        var digits = ShortForm(code);
        lock (_lock)
        {
            if (digits is not null)
            {
                if (_short is null) return _shortLocked ? ClaimResult.TooManyTries : ClaimResult.Expired;
                if (nowMs > _expiresAt) { End(); return ClaimResult.Expired; }
                if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(digits), Encoding.ASCII.GetBytes(_short)))
                {
                    if (++_shortFailures < MaxShortFailures) return ClaimResult.Wrong;
                    _short = null;
                    _shortLocked = true;
                    return ClaimResult.TooManyTries;
                }
            }
            else
            {
                if (_code is null) return ClaimResult.Expired;
                if (nowMs > _expiresAt) { End(); return ClaimResult.Expired; }
                if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(code), _code))
                {
                    if (++_failures >= MaxFailures) _code = null;
                    return ClaimResult.Wrong;
                }
            }
            End(); // one phone per pairing, whichever code it used
            Interlocked.Increment(ref _claims);
            return ClaimResult.Paired;
        }
    }

    private void End() { _code = null; _short = null; }

    /// <summary>The six digits of a typed code ("482913", "482 913", "482-913"), or null for anything else.</summary>
    internal static string? ShortForm(string code)
    {
        var digits = new string(code.Where(c => c != ' ' && c != '-').ToArray());
        return digits.Length == 6 && digits.All(char.IsAsciiDigit) ? digits : null;
    }

    /// <summary>The reason a refused claim gives the app, so it can say what to do (Enter code shows it).</summary>
    public static string Reason(ClaimResult result) => result switch
    {
        ClaimResult.Expired => "expired",
        ClaimResult.TooManyTries => "too-many-tries",
        _ => "wrong",
    };

    /// <summary>
    /// The code from a <c>POST /api/pair/claim</c> body, or null for anything else. Anyone on the Wi-Fi can send this
    /// request without the key, so every bad body (wrong or missing Content-Type, unknown charset, malformed or
    /// oversized JSON) must end as a plain refusal, not as an unhandled exception that is logged to agent.log.
    /// </summary>
    internal static async Task<string?> ReadClaimCodeAsync(HttpRequest req)
    {
        string? code = null;
        // the body limit (1 KB, set by the middleware for keyless requests) also stops chunked uploads without a length
        try { code = (await req.ReadFromJsonAsync<PairClaim>())?.Code; }
        catch (Exception e) when (e is System.Text.Json.JsonException or BadHttpRequestException or IOException
            or InvalidOperationException) { } // InvalidOperationException: not JSON, or a charset .NET does not know
        return code is { Length: > 0 and <= 64 } ? code : null;
    }

    /// <summary>
    /// The link in the QR code. Everything is in the fragment (after <c>#</c>), which browsers never send to a server,
    /// so opening the link in a browser instead of the app does not leak the code to the web page's host.
    /// </summary>
    public static string Link(string pc, string fingerprint, int port, IEnumerable<string> hosts, string code) =>
        "https://arinzhrsrp.github.io/NookPad/pair/#v=1"
        + "&pc=" + Uri.EscapeDataString(pc)
        + "&fp=" + fingerprint
        + "&port=" + port
        + "&h=" + string.Join(",", hosts.Select(Uri.EscapeDataString))
        + "&c=" + code;

    /// <summary>
    /// The start of the certificate fingerprint ("AB12 CD34"): the settings page shows it next to the QR code and the
    /// phone shows it in its confirmation, so a pairing link from anyone else is easy to spot.
    /// </summary>
    public static string Check(string fingerprint) =>
        fingerprint.Length < 8 ? fingerprint.ToUpperInvariant() : $"{fingerprint[..4]} {fingerprint[4..8]}".ToUpperInvariant();

    /// <summary>A QR code as SVG markup (shown through an &lt;img&gt;, so it cannot run anything).</summary>
    public static string Svg(string text)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        return new SvgQRCode(data).GetGraphic(8, "#000000", "#ffffff", drawQuietZones: true);
    }
}
