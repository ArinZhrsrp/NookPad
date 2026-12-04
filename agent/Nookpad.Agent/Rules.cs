using System.Globalization;

namespace Nookpad.Agent;

public sealed record Notice(long Id, string Text, long At);
public sealed record RuleState(int Index, bool Active, string Do, string DoValue, string Name = "");
public sealed record PushedValue(string Name, string Value, long At);
public sealed record ApprovalCard(string Id, string Tool, string Summary, long At, int Seconds);

/// <summary>
/// Evaluates the rules set in the dashboard every 2 seconds, keeps what automations pushed in (values and notices), and holds
/// the permission prompts a Claude Code hook asked the phone about. Phones read it all at /api/live. Only the computer
/// itself can push a value, a notice or an approval request (those routes are not served on the Wi-Fi port).
/// </summary>
public sealed class RuleEngine
{
    private readonly object _gate = new();
    private readonly Dictionary<string, (string Value, long At)> _values = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Notice> _inbox = [];
    private readonly List<Notice> _notices = [];
    private readonly List<(ApprovalCard Card, TaskCompletionSource<bool?> Done)> _approvals = [];
    private List<RuleState> _states = [];
    private bool[] _was = [];
    private DateTime _cpuSince = DateTime.MaxValue;
    private long _next = 1;

    public void Push(string name, string value) { lock (_gate) { if (_values.Count < 50 || _values.ContainsKey(name)) _values[name] = (value, Now()); } }

    public void Notify(string text)
    {
        text = text.Trim(); if (text.Length == 0) return; if (text.Length > 120) text = text[..120];
        lock (_gate)
        {
            var notice = new Notice(_next++, text, Now());
            _notices.Add(notice); if (_notices.Count > 20) _notices.RemoveAt(0);
            _inbox.Add(notice); if (_inbox.Count > 30) _inbox.RemoveAt(0);   // the inbox keeps what the banner has let go
        }
    }

    /// <summary>What automations pushed in (each value with when), and the last 30 notices, newest last.</summary>
    public object Pushed()
    {
        lock (_gate) return new { values = _values.Select(kv => new PushedValue(kv.Key, kv.Value.Value, kv.Value.At)).OrderBy(v => v.Name, StringComparer.OrdinalIgnoreCase).ToList(), inbox = _inbox.ToList() };
    }

    private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    public object Live()
    {
        lock (_gate)
        {
            var cut = Now() - 60_000;
            _notices.RemoveAll(n => n.At < cut);
            return new { rules = _states, notices = _notices.ToList(), approvals = _approvals.Select(a => a.Card).ToList() };
        }
    }

    // ------------------------------------------------------------ approvals (Claude Code permission prompts)
    /// <summary>Asks the phone and waits up to <paramref name="seconds"/>: true = allow, false = deny, null = nobody answered.</summary>
    public async Task<bool?> Ask(string tool, string summary, int seconds, CancellationToken ct)
    {
        seconds = Math.Clamp(seconds, 5, 120);
        tool = tool.Length > 40 ? tool[..40] : tool; summary = summary.Length > 300 ? summary[..300] : summary;
        var done = new TaskCompletionSource<bool?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var card = new ApprovalCard(Guid.NewGuid().ToString("N")[..10], tool, summary, Now(), seconds);
        lock (_gate)
        {
            if (_approvals.Count >= 5) return null;
            _approvals.Add((card, done));
        }
        try { return await done.Task.WaitAsync(TimeSpan.FromSeconds(seconds), ct); }
        catch (Exception e) when (e is TimeoutException or OperationCanceledException) { return null; }
        finally { lock (_gate) _approvals.RemoveAll(a => a.Card.Id == card.Id); }
    }

    public bool Answer(string id, bool allow)
    {
        TaskCompletionSource<bool?>? done;
        lock (_gate) done = _approvals.FirstOrDefault(a => a.Card.Id == id).Done;
        return done?.TrySetResult(allow) ?? false;
    }

    // ------------------------------------------------------------ evaluating the rules
    public async Task Run(Func<PanelSettings?> settings, ComputerTools tools, IMediaSource media, SystemStats stats, CalendarFeed calendar,
        Func<int, Task> runShortcut, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try { await Tick(settings()?.Rules ?? [], tools, media, stats, calendar, runShortcut, ct); } catch (Exception e) when (e is not OperationCanceledException) { }
            try { await Task.Delay(2000, ct); } catch (OperationCanceledException) { return; }
        }
    }

    private async Task Tick(List<PanelRule> rules, ComputerTools tools, IMediaSource media, SystemStats stats, CalendarFeed calendar, Func<int, Task> runShortcut, CancellationToken ct)
    {
        var onair = rules.Any(r => r.Enabled && r.When is "mic" or "camera") ? await Task.Run(tools.OnAir, ct) : null;
        var front = rules.Any(r => r.Enabled && r.When == "app") ? await Task.Run(tools.Frontmost, ct) : null;
        List<BatteryInfo>? bats = rules.Any(r => r.Enabled && r.When == "battery") ? await Task.Run(tools.Batteries, ct) : null;
        var cpu = stats.Current.CpuPercent;
        // CPU must stay above its limit for 15 s, so one spike does not fire a rule
        var cpuLimit = rules.Where(r => r.Enabled && r.When == "cpu").Select(r => int.Parse(r.WhenValue, CultureInfo.InvariantCulture)).DefaultIfEmpty(101).Min();
        if (cpu is { } c && c >= cpuLimit) { if (_cpuSince == DateTime.MaxValue) _cpuSince = DateTime.UtcNow; } else _cpuSince = DateTime.MaxValue;
        IReadOnlyList<CalEvent>? events = null;

        var states = new List<RuleState>(); var was = new bool[rules.Count];
        for (var i = 0; i < rules.Count; i++)
        {
            var r = rules[i]; var active = false;
            if (r.Enabled)
            {
                switch (r.When)
                {
                    case "mic": active = onair?.Mic == true; break;
                    case "camera": active = onair?.Camera == true; break;
                    case "media": active = media.Current.Playing; break;
                    case "app": active = front is not null && front.Contains(r.WhenValue, StringComparison.OrdinalIgnoreCase); break;
                    case "cpu": active = cpu is { } v && v >= int.Parse(r.WhenValue, CultureInfo.InvariantCulture) && DateTime.UtcNow - _cpuSince >= TimeSpan.FromSeconds(15); break;
                    case "battery": active = bats?.FirstOrDefault(b => b.Kind == "mac") is { Charging: not true } mac && mac.Percent <= int.Parse(r.WhenValue, CultureInfo.InvariantCulture); break;
                    case "event":
                        events ??= (await calendar.Get(Settings(rules), DateTimeOffset.Now, DateTimeOffset.Now.AddHours(3), ct)).Events;
                        var mins = int.Parse(r.WhenValue, CultureInfo.InvariantCulture);
                        active = events.Any(e => !e.AllDay && e.Start > DateTimeOffset.Now && e.Start - DateTimeOffset.Now <= TimeSpan.FromMinutes(mins)); break;
                    case "value": active = ValueMatches(r.WhenValue); break;
                }
            }
            was[i] = active;
            states.Add(new(i, active, r.Do, r.DoValue, r.Name ?? ""));
            if (active && !(i < _was.Length && _was[i]))   // the moment it becomes true
            {
                if (r.Do == "notify") Notify(r.DoValue);
                else if (r.Do == "shortcut") await runShortcut(int.Parse(r.DoValue, CultureInfo.InvariantCulture) - 1);
            }
        }
        lock (_gate) { _states = states; _was = was; }
    }

    // the calendar addresses live in the settings, not in the rule list: the engine reads them through this hook
    public Func<List<PanelCalendar>> CalendarsOf { get; set; } = () => [];
    private List<PanelCalendar> Settings(List<PanelRule> _) => CalendarsOf();

    internal bool ValueMatches(string cond)
    {
        var m = System.Text.RegularExpressions.Regex.Match(cond, @"^([^=<>]+)(>=|<=|=)(.+)$");
        if (!m.Success) return false;
        string? have = null; lock (_gate) if (_values.TryGetValue(m.Groups[1].Value, out var hv)) have = hv.Value;
        if (have is null) return false;
        var want = m.Groups[3].Value;
        if (m.Groups[2].Value == "=") return string.Equals(have, want, StringComparison.OrdinalIgnoreCase);
        if (!double.TryParse(have, NumberStyles.Float, CultureInfo.InvariantCulture, out var a) || !double.TryParse(want, NumberStyles.Float, CultureInfo.InvariantCulture, out var b)) return false;
        return m.Groups[2].Value == ">=" ? a >= b : a <= b;
    }
}
