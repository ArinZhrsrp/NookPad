using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Nookpad.Agent;

/// <summary>One Claude limit: how much of it is used and when it starts again.</summary>
/// <summary>One limit. Kind is session, weekly or weekly_scoped (Model names the model), else Anthropic's own kind; the panel
/// names it in its language, and Label is the English name for anything else.</summary>
public sealed record ClaudeLimit(string Kind, string Label, double Percent, DateTimeOffset? ResetsAt, long? WindowSeconds, string? Model = null);

/// <summary>What the AI page shows for Claude. <see cref="Error"/> set with the last good limits kept.</summary>
public sealed record ClaudeUsageInfo(bool SignedIn, string? Plan, IReadOnlyList<ClaudeLimit> Limits, double? Extra, DateTimeOffset? CheckedAt, string? Error);

/// <summary>
/// The Claude quota: api.anthropic.com/api/oauth/usage with Claude Code's own sign-in
/// (~/.claude/.credentials.json, or on macOS, when that token is missing or expired, the "Claude Code-credentials"
/// Keychain item). Read-only: Nookpad never refreshes the token. Checked at most every 3 minutes, and only while a
/// phone asks (the AI page is open); a 429 waits for its Retry-After.
/// </summary>
public sealed class ClaudeUsage(ILogger log)
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private static readonly TimeSpan Every = TimeSpan.FromMinutes(3);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private ClaudeUsageInfo _last = new(false, null, [], null, null, null);
    private DateTimeOffset _next = DateTimeOffset.MinValue;

    /// <summary>The last reading, checking again first when it is due.</summary>
    public async Task<ClaudeUsageInfo> Get(CancellationToken ct)
    {
        if (DateTimeOffset.UtcNow < _next) return _last;
        await _gate.WaitAsync(ct);
        try
        {
            if (DateTimeOffset.UtcNow < _next) return _last;
            _next = DateTimeOffset.UtcNow + Every;
            var sign = await Task.Run(SignIn, ct);
            if (sign is null)
                return _last = new(false, null, [], null, null, "Claude Code is not signed in on this computer (run `claude` and log in).");
            await Fetch(sign.Value.Token, sign.Value.Plan, ct);
            return _last;
        }
        finally { _gate.Release(); }
    }

    private async Task Fetch(string token, string? plan, CancellationToken ct)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, "https://api.anthropic.com/api/oauth/usage");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            req.Headers.Add("anthropic-beta", "oauth-2025-04-20");
            using var res = await Http.SendAsync(req, ct);
            if (res.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable)
            {
                var wait = res.Headers.RetryAfter?.Delta ?? TimeSpan.FromMinutes(5);
                _next = DateTimeOffset.UtcNow + (wait > TimeSpan.FromHours(1) ? TimeSpan.FromHours(1) : wait);
                _last = _last with { SignedIn = true, Plan = plan, Error = "Anthropic asked to wait a while; showing the last values." };
                return;
            }
            if (res.StatusCode == HttpStatusCode.Unauthorized)
            {
                _last = _last with { SignedIn = true, Plan = plan, Error = "Claude Code's sign-in was refused. Open `claude` once so it renews the sign-in." };
                return;
            }
            if (!res.IsSuccessStatusCode)
            {
                _last = _last with { SignedIn = true, Plan = plan, Error = $"Could not read the quota (HTTP {(int)res.StatusCode})." };
                return;
            }
            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
            _last = new(true, plan, Parse(doc.RootElement), Extra(doc.RootElement), DateTimeOffset.UtcNow, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _next = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(30);
            log.LogInformation("claude usage: {Error}", ex.Message);
            _last = _last with { SignedIn = true, Plan = plan, Error = "Could not reach Anthropic; showing the last values." };
        }
    }

    /// <summary>The limits in the answer: the current `limits` list, else the older five_hour / seven_day fields.</summary>
    internal static List<ClaudeLimit> Parse(JsonElement root)
    {
        var list = new List<ClaudeLimit>();
        if (root.ValueKind != JsonValueKind.Object) return list;
        if (root.TryGetProperty("limits", out var limits) && limits.ValueKind == JsonValueKind.Array)
            foreach (var l in limits.EnumerateArray())
            {
                if (l.ValueKind != JsonValueKind.Object) continue;
                var model = l.TryGetProperty("scope", out var sc) && sc.ValueKind == JsonValueKind.Object
                    && sc.TryGetProperty("model", out var m) && m.ValueKind == JsonValueKind.Object ? Str(m, "display_name") : null;
                var (kind, label, window) = Str(l, "kind") switch
                {
                    "session" => ("session", "5-hour session", 5 * 3600L),
                    "weekly_all" => ("weekly", "Weekly", 7 * 86400L),
                    "weekly_scoped" => ("weekly_scoped", $"Weekly · {model ?? "model"}", 7 * 86400L),
                    var k => (k ?? "limit", k ?? "Limit", 0L),
                };
                list.Add(new(kind, label, Num(l, "percent") ?? 0, Time(Str(l, "resets_at")), window > 0 ? window : null, kind == "weekly_scoped" ? model : null));
            }
        if (list.Count == 0)
            foreach (var (key, kind, label, window, model) in new[] { ("five_hour", "session", "5-hour session", 18000L, (string?)null), ("seven_day", "weekly", "Weekly", 604800L, null), ("seven_day_opus", "weekly_scoped", "Weekly · Opus", 604800L, "Opus") })
                if (root.TryGetProperty(key, out var o) && o.ValueKind == JsonValueKind.Object)
                    list.Add(new(kind, label, Num(o, "utilization") ?? 0, Time(Str(o, "resets_at")), window, model));
        return list;
    }

    /// <summary>How much of the extra usage is used, in percent, when it is switched on.</summary>
    internal static double? Extra(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty("extra_usage", out var x) && x.ValueKind == JsonValueKind.Object
        && x.TryGetProperty("is_enabled", out var en) && en.ValueKind == JsonValueKind.True
            ? Num(x, "utilization") ?? 0 : null;

    /// <summary>Claude Code's token and plan: the credentials file when its token is still good, else the macOS Keychain.</summary>
    private static (string Token, string? Plan)? SignIn()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var file = Path.Combine(Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR") is { Length: > 0 } dir ? dir : Path.Combine(home, ".claude"), ".credentials.json");
        string? json = null;
        try { if (File.Exists(file)) json = File.ReadAllText(file); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        if (FromJson(json) is { } fromFile) return fromFile;
        if (OperatingSystem.IsMacOS() && FromJson(Sh.RunWithTimeout(5000, "security", "find-generic-password", "-s", "Claude Code-credentials", "-w")) is { } fromKeychain)
            return fromKeychain;
        return null;
    }

    /// <summary>The token in Claude Code's credentials JSON, when it has one that has not expired.</summary>
    internal static (string Token, string? Plan)? FromJson(string? json, long? nowMs = null)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("claudeAiOauth", out var o) || o.ValueKind != JsonValueKind.Object) return null;
            if (Str(o, "accessToken") is not { Length: > 0 } token) return null;
            var expires = o.TryGetProperty("expiresAt", out var e) && e.ValueKind == JsonValueKind.Number && e.TryGetInt64(out var ms) ? ms : 0;
            if (expires > 0 && expires <= (nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())) return null;
            var plan = Str(o, "subscriptionType") switch { "team" => "Team", "max" => "Max", "pro" => "Pro", "enterprise" => "Enterprise", var s => s };
            return (token, plan);
        }
        catch (JsonException) { return null; }
    }

    private static string? Str(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    private static double? Num(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;
    private static DateTimeOffset? Time(string? s) => DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var t) ? t : null;
}
