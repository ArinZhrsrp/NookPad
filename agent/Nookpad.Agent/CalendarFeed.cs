using System.Collections.Concurrent;
using System.Globalization;

namespace Nookpad.Agent;

/// <summary>One calendar event, in the window the panel asked for. Start and End are absolute; AllDay events start at midnight of their first day.</summary>
public sealed record CalEvent(string Title, DateTimeOffset Start, DateTimeOffset End, bool AllDay, string Calendar, string? Location);

public sealed record CalendarAnswer(IReadOnlyList<CalEvent> Events, IReadOnlyList<string> Errors, int Configured);

/// <summary>
/// The calendars set in the dashboard (ICS addresses: Google, Outlook, iCloud). The agent fetches them, since a phone's web view
/// is not allowed to read another site, keeps each for 5 minutes, and answers with the events of a window. Repeating events
/// (DAILY, WEEKLY with BYDAY, MONTHLY, YEARLY; INTERVAL, COUNT, UNTIL, EXDATE) are expanded here.
/// </summary>
public sealed class CalendarFeed
{
    private sealed record Cached(DateTimeOffset At, string Text);
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private static readonly TimeSpan Fresh = TimeSpan.FromMinutes(5);
    private const int MaxBytes = 5_000_000, MaxPerEvent = 800;
    private readonly ConcurrentDictionary<string, Cached> _cache = new();

    public async Task<CalendarAnswer> Get(IReadOnlyList<PanelCalendar> calendars, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var events = new List<CalEvent>(); var errors = new List<string>();
        foreach (var c in calendars)
        {
            try { events.AddRange(Parse(await Text(c.Url, ct), c.Name, from, to)); }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or InvalidDataException or UriFormatException)
            { errors.Add($"{c.Name}: {(e is TaskCanceledException ? "no answer" : e.Message)}"); }
        }
        return new(events.OrderBy(e => e.Start).ThenBy(e => e.Title, StringComparer.Ordinal).ToList(), errors, calendars.Count);
    }

    private async Task<string> Text(string url, CancellationToken ct)
    {
        if (_cache.TryGetValue(url, out var c) && DateTimeOffset.UtcNow - c.At < Fresh) return c.Text;
        try
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https")) throw new UriFormatException("not an http(s) address");
            using var res = await Http.GetAsync(u, HttpCompletionOption.ResponseHeadersRead, ct);
            res.EnsureSuccessStatusCode();
            await using var s = await res.Content.ReadAsStreamAsync(ct);
            using var buf = new MemoryStream(); var chunk = new byte[16384]; int n;
            while ((n = await s.ReadAsync(chunk, ct)) > 0) { buf.Write(chunk, 0, n); if (buf.Length > MaxBytes) throw new InvalidDataException("calendar too large"); }
            var text = System.Text.Encoding.UTF8.GetString(buf.ToArray());
            _cache[url] = new(DateTimeOffset.UtcNow, text);
            return text;
        }
        catch when (c is not null) { return c.Text; }   // an old copy is better than none
    }

    // ---------------------------------------------------------------- ICS
    private sealed record Prop(string Name, Dictionary<string, string> Args, string Value);

    private static IEnumerable<Prop> Lines(string ics)
    {
        var unfolded = new List<string>();
        foreach (var raw in ics.Replace("\r\n", "\n").Split('\n'))
        {
            if (raw.Length > 0 && (raw[0] == ' ' || raw[0] == '\t') && unfolded.Count > 0) unfolded[^1] += raw[1..];
            else unfolded.Add(raw);
        }
        foreach (var l in unfolded)
        {
            var colon = IndexOutsideQuotes(l, ':'); if (colon <= 0) continue;
            var head = l[..colon].Split(';'); var args = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var a in head.Skip(1)) { var eq = a.IndexOf('='); if (eq > 0) args[a[..eq]] = a[(eq + 1)..].Trim('"'); }
            yield return new(head[0].ToUpperInvariant(), args, l[(colon + 1)..]);
        }
    }

    private static int IndexOutsideQuotes(string s, char c) { var q = false; for (var i = 0; i < s.Length; i++) { if (s[i] == '"') q = !q; else if (s[i] == c && !q) return i; } return -1; }

    private static string Unescape(string s) => s.Replace("\\n", " ").Replace("\\N", " ").Replace("\\,", ",").Replace("\\;", ";").Replace("\\\\", "\\");

    /// <summary>A DTSTART/DTEND/EXDATE value: the wall time, the zone it is in, and whether it is a date alone.</summary>
    private static (DateTime Wall, TimeZoneInfo Zone, bool Date)? Moment(Prop p)
    {
        var v = p.Value.Trim();
        if (v.Length == 8 && DateTime.TryParseExact(v, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return (d, TimeZoneInfo.Local, true);
        var utc = v.EndsWith('Z'); if (utc) v = v[..^1];
        if (!DateTime.TryParseExact(v, "yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)) return null;
        if (utc) return (t, TimeZoneInfo.Utc, false);
        if (p.Args.TryGetValue("TZID", out var id))
            try { return (t, TimeZoneInfo.FindSystemTimeZoneById(id), false); } catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException) { }
        return (t, TimeZoneInfo.Local, false);
    }

    private static DateTimeOffset At(DateTime wall, TimeZoneInfo z)
    {
        if (z.IsInvalidTime(wall)) wall = wall.AddHours(1);
        return new(wall, z.GetUtcOffset(wall));
    }

    internal static IEnumerable<CalEvent> Parse(string ics, string calendar, DateTimeOffset from, DateTimeOffset to)
    {
        var result = new List<CalEvent>();
        List<Prop>? cur = null;
        foreach (var p in Lines(ics))
        {
            if (p.Name == "BEGIN" && p.Value == "VEVENT") cur = [];
            else if (p.Name == "END" && p.Value == "VEVENT" && cur is not null) { Expand(cur, calendar, from, to, result); cur = null; }
            else cur?.Add(p);
        }
        return result;
    }

    private static void Expand(List<Prop> ev, string calendar, DateTimeOffset from, DateTimeOffset to, List<CalEvent> into)
    {
        if (ev.FirstOrDefault(p => p.Name == "STATUS")?.Value.Equals("CANCELLED", StringComparison.OrdinalIgnoreCase) == true) return;
        var ds = ev.FirstOrDefault(p => p.Name == "DTSTART"); if (ds is null || Moment(ds) is not { } s) return;
        var de = ev.FirstOrDefault(p => p.Name == "DTEND"); var e = de is null ? null : Moment(de);
        var title = Unescape(ev.FirstOrDefault(p => p.Name == "SUMMARY")?.Value ?? "").Trim(); if (title.Length == 0) title = "(no title)";
        var where = Unescape(ev.FirstOrDefault(p => p.Name == "LOCATION")?.Value ?? "").Trim();
        var length = e is { } ee ? ee.Wall - s.Wall : s.Date ? TimeSpan.FromDays(1) : TimeSpan.Zero;
        if (length < TimeSpan.Zero) length = TimeSpan.Zero;
        var ex = ev.Where(p => p.Name == "EXDATE").SelectMany(p => p.Value.Split(',').Select(v => Moment(p with { Value = v }))).Where(m => m is not null).Select(m => m!.Value.Wall).ToHashSet();

        void Add(DateTime wall)
        {
            if (ex.Contains(wall)) return;
            var start = At(s.Date ? wall.Date : wall, s.Zone); var end = At((s.Date ? wall.Date : wall) + length, s.Zone);
            if (end < from) return;
            if (start >= to) return;
            into.Add(new(title, start, end, s.Date, calendar, where.Length == 0 ? null : where));
        }

        var rule = ev.FirstOrDefault(p => p.Name == "RRULE")?.Value;
        if (rule is null) { Add(s.Wall); return; }
        var r = rule.Split(';').Select(x => x.Split('=', 2)).Where(x => x.Length == 2).ToDictionary(x => x[0].ToUpperInvariant(), x => x[1]);
        var interval = r.TryGetValue("INTERVAL", out var iv) && int.TryParse(iv, out var ivn) && ivn > 0 ? ivn : 1;
        var count = r.TryGetValue("COUNT", out var cs) && int.TryParse(cs, out var cn) ? cn : int.MaxValue;
        DateTime? until = r.TryGetValue("UNTIL", out var us) && Moment(new("UNTIL", [], us)) is { } um ? (um.Zone.Equals(TimeZoneInfo.Utc) ? TimeZoneInfo.ConvertTimeFromUtc(um.Wall, s.Zone) : um.Wall) + (um.Date ? TimeSpan.FromDays(1) - TimeSpan.FromSeconds(1) : TimeSpan.Zero) : null;
        var limit = to.UtcDateTime.AddDays(1);
        var produced = 0; var steps = 0;
        bool Go(DateTime wall)
        {
            if (until is { } u && wall > u) return false;
            if (produced >= count || steps++ > MaxPerEvent * 4) return false;
            if (At(wall, s.Zone).UtcDateTime > limit) return false;
            produced++; Add(wall); return true;
        }
        switch (r.GetValueOrDefault("FREQ", "").ToUpperInvariant())
        {
            case "DAILY": for (var w = s.Wall; Go(w); w = w.AddDays(interval)) { } break;
            case "WEEKLY":
            {
                var days = r.TryGetValue("BYDAY", out var bd) ? bd.Split(',').Select(Day).Where(x => x is not null).Select(x => x!.Value).ToList() : [s.Wall.DayOfWeek];
                if (days.Count == 0) days = [s.Wall.DayOfWeek];
                var weekStart = s.Wall.Date.AddDays(-(((int)s.Wall.DayOfWeek + 6) % 7));   // Monday of the first week
                for (var wk = weekStart; ; wk = wk.AddDays(7 * interval))
                {
                    var ok = true;
                    foreach (var d in days.OrderBy(d => ((int)d + 6) % 7))
                    {
                        var date = wk.AddDays(((int)d + 6) % 7); var wall = date + s.Wall.TimeOfDay;
                        if (wall < s.Wall) continue;
                        if (!Go(wall)) { ok = false; break; }
                    }
                    if (!ok) break;
                }
                break;
            }
            case "MONTHLY": for (var n = 0; ; n += interval) { var w = Clamp(s.Wall, s.Wall.AddMonths(n), s.Wall.Day, n); if (w is null) continue; if (!Go(w.Value)) break; } break;
            case "YEARLY": for (var n = 0; ; n += interval) { var w = Clamp(s.Wall, s.Wall.AddYears(n), s.Wall.Day, n * 12); if (w is null) continue; if (!Go(w.Value)) break; } break;
            default: Add(s.Wall); break;
        }
    }

    // a monthly event on the 31st is skipped in months without one, as calendars do
    private static DateTime? Clamp(DateTime first, DateTime moved, int day, int months) => moved.Day == day || months == 0 ? moved : null;

    private static DayOfWeek? Day(string code)
    {
        var c = code.Trim().ToUpperInvariant(); c = c.Length > 2 ? c[^2..] : c;
        return c switch { "MO" => DayOfWeek.Monday, "TU" => DayOfWeek.Tuesday, "WE" => DayOfWeek.Wednesday, "TH" => DayOfWeek.Thursday, "FR" => DayOfWeek.Friday, "SA" => DayOfWeek.Saturday, "SU" => DayOfWeek.Sunday, _ => null };
    }
}
