using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Nookpad.Agent;

/// <summary>A widget on a page's 12 × 6 grid: column, row, width and height in cells.</summary>
public sealed record PanelWidget(string Type, int X, int Y, int W, int H, Dictionary<string, string>? Options = null);

/// <summary>A page of the phone panel: its name on the rail, its widgets, and whether the phone shows it.</summary>
public sealed record PanelPage(string Title, List<PanelWidget> Widgets, bool Shown = true);

/// <summary>
/// How the panel's cards look. Material: glass (a tinted sheen), solid, outline or clear. Background: the moonlit
/// picture (image), one colour (solid), two colours (gradient), or the person's own picture (custom, a data: URL).
/// </summary>
public sealed record PanelStyle(
    string Material = "glass", int Radius = 16, string Accent = "#f6bcd6",
    string Cpu = "#8fe6d3", string Gpu = "#aec7ff", string Ram = "#dbb8ff", string Net = "#ffd28a",
    string Background = "image", string BgColor = "#2a2c4a", string BgColor2 = "#6a3d7a", string? BgImage = null);

/// <summary>Language is en (the default), ms, or auto (the phone's or browser's own): the panel, the dashboard and the settings page follow it.</summary>
/// <summary>Where the person is (the weather, air quality and prayer times follow it), as a name and coordinates.</summary>
public sealed record PanelPlace(string Name, double Lat, double Lon);

/// <summary>A calendar to read: a name and its ICS address (Google, Outlook or iCloud give one).</summary>
public sealed record PanelCalendar(string Name, string Url);

/// <summary>A button saved on this computer: app (open it), url (http/https), media (playpause/next/previous), volume (up/down/mute). App ties it to the app console.</summary>
public sealed record PanelShortcut(string Label, string Kind, string Value, string? App = null, string? Icon = null, string? Color = null);

/// <summary>
/// What the time and weather widgets need: the place, Celsius or Fahrenheit, the prayer-time method (jakim, mwl, isna, egypt,
/// karachi, makkah), the pomodoro lengths in minutes, the calendars, and the shortcuts the grid and the app console show.
/// </summary>
/// <summary>
/// "When this is true, do that." When: mic, camera, media (something plays), app (this app is in front), cpu (at or above N %
/// for 15 s), battery (this Mac at or below N % and not charging), event (a calendar event starts within N minutes),
/// value (a pushed value: name=text, name>=N or name<=N). Do: notify (text), page (a page title), shortcut (its number, 1-based).
/// </summary>
public sealed record PanelRule(string Name, bool Enabled, string When, string WhenValue, string Do, string DoValue);

/// <summary>How the panel moves by itself: switch page every N seconds (0 = off, 5–600), go back to the first page after N seconds
/// without a touch (0 = off, 10–3600), and show the dim standby clock after N minutes without a touch (0 = off, 1–120).</summary>
public sealed record PanelNav(int AutoSwitch = 0, int IdleHome = 0, int Standby = 0);

/// <summary>The phone bridge, both switches off until chosen here: copy text from the phone to this computer's clipboard, and show the phone's notifications on this computer.</summary>
public sealed record PanelBridge(bool Clipboard = false, bool Notifications = false);

public sealed record PanelZone(string Name, string Tz);

public sealed record PanelSettings(PanelPlace? Place = null, string Units = "c", string Prayer = "jakim",
    int PomodoroWork = 25, int PomodoroShort = 5, int PomodoroLong = 15, List<PanelCalendar>? Calendars = null, List<PanelShortcut>? Shortcuts = null, List<PanelRule>? Rules = null, PanelNav? Nav = null, string? Html = null, PanelBridge? Bridge = null, List<PanelZone>? Zones = null);

public sealed record PanelLayout(List<PanelPage> Pages, PanelStyle Style, string Language = "en", PanelSettings? Settings = null);

/// <summary>
/// The panel's pages and look, set on the settings page (Rupa panel) and read by every phone. Kept in panel.json next to
/// config.json; whatever comes in is cleaned up first, so a phone always gets a layout it can draw.
/// </summary>
public static class PanelLayouts
{
    /// <summary>Every widget the panel knows. Each one can be on one page only.</summary>
    public static readonly string[] Widgets = ["cpu", "gpu", "ram", "net", "music", "windows", "tabs", "claude",
        "calendar", "nextup", "prayer", "pomodoro", "focus", "stopwatch", "timer", "forecast", "air",
        "processes", "volume", "batteries", "onair", "shortcuts", "appconsole", "deck", "html", "alarm", "dictation", "mic", "clock", "worldclock", "analog", "quote", "checklist", "note", "counter", "progress",
        "sun", "moon", "wordclock", "breathe", "battery", "gauge", "quotaring", "topprocs", "agenda", "push", "inbox", "rules", "exchange", "crypto", "hackernews"];

    /// <summary>Widgets that exist once only (they own a list or a player on the phone); every other widget may be placed more than once.</summary>
    public static readonly string[] Single = ["cpu", "gpu", "ram", "net", "music", "windows", "tabs", "claude", "processes", "onair", "mic", "html"];

    public const int MaxHtml = 20_000;
    public const int MaxPages = 8, MaxTitle = 24, MaxImage = 4_000_000, Columns = 12, Rows = 6;

    private static readonly string[] Materials = ["glass", "solid", "outline", "clear"];
    private static readonly string[] Backgrounds = ["image", "solid", "gradient", "custom"];
    private static readonly Regex Hex = new("^#[0-9a-fA-F]{6}$", RegexOptions.Compiled);
    private static readonly Regex Image = new("^data:image/(jpeg|png|webp);base64,[A-Za-z0-9+/=]+$", RegexOptions.Compiled);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>The panel as it was before it could be changed: PC, Windows, Tabs, AI.</summary>
    /// <summary>What a new install, a reset and a blank profile start with: the Default setup (its pages and shortcut keys).</summary>
    public static PanelLayout Default() => Templates.ApplySetup("default", Classic())!;

    /// <summary>The first Nookpad panel: PC, Windows, Tabs and AI.</summary>
    public static PanelLayout Classic() => new(
    [
        new("PC", [new("cpu", 0, 0, 3, 3), new("gpu", 3, 0, 3, 3), new("ram", 0, 3, 3, 3), new("net", 3, 3, 3, 3), new("music", 6, 0, 6, 6)]),
        new("Windows", [new("windows", 0, 0, 12, 6)]),
        new("Tabs", [new("tabs", 0, 0, 12, 6)]),
        new("AI", [new("claude", 0, 0, 12, 6)]),
    ], new PanelStyle(), Settings: new(Shortcuts: Templates.StarterShortcuts(), Nav: new(0, 90, 0)));

    private static string File(string? dir) => Path.Combine(dir ?? AppPaths.ConfigDir, "panel.json");

    public static PanelLayout Load(string? dir = null)
    {
        try
        {
            var path = File(dir);
            if (System.IO.File.Exists(path)) return Normalize(JsonSerializer.Deserialize<PanelLayout>(System.IO.File.ReadAllText(path), Json));
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { }
        return Default();
    }

    public static PanelLayout Save(PanelLayout? layout, string? dir = null)
    {
        var clean = Normalize(layout);
        var path = File(dir);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".tmp";
        System.IO.File.WriteAllText(tmp, JsonSerializer.Serialize(clean, Json));
        System.IO.File.Move(tmp, path, overwrite: true);
        return clean;
    }

    public static void Reset(string? dir = null)
    {
        try { System.IO.File.Delete(File(dir)); } catch (IOException) { }
    }

    /// <summary>A short tag for one layout, so a phone asks for the whole of it (a picture may be in it) only when it changed.</summary>
    public static string Version(PanelLayout layout) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(layout, Json))))[..12].ToLowerInvariant();

    /// <summary>
    /// A layout every phone can draw: at most 8 pages with a name, at least one of them shown; known widgets only, each on
    /// one page, inside the 12 × 6 grid and not over another (one that overlaps is dropped); colours as #rrggbb,
    /// corners 0–32, and a picture only when it is a JPEG, PNG or WebP of at most 4 MB.
    /// </summary>
    public static PanelLayout Normalize(PanelLayout? layout)
    {
        if (layout?.Pages is not { Count: > 0 }) return layout?.Style is null ? Default() : Default() with { Style = Clean(layout.Style), Language = CleanLanguage(layout.Language), Settings = CleanSettings(layout.Settings) };
        var used = new HashSet<string>(StringComparer.Ordinal);
        var pages = new List<PanelPage>();
        foreach (var p in layout.Pages.Where(p => p is not null).Take(MaxPages))
        {
            var title = (p.Title ?? "").Trim();
            if (title.Length > MaxTitle) title = title[..MaxTitle];
            if (title.Length == 0) title = "Page " + (pages.Count + 1);
            var taken = new bool[Columns, Rows];
            var widgets = new List<PanelWidget>();
            foreach (var w in p.Widgets ?? [])
            {
                if (w?.Type is null || !Widgets.Contains(w.Type) || (Single.Contains(w.Type) && used.Contains(w.Type))) continue;
                var cw = Math.Clamp(w.W, 1, Columns); var ch = Math.Clamp(w.H, 1, Rows);
                var cx = Math.Clamp(w.X, 0, Columns - cw); var cy = Math.Clamp(w.Y, 0, Rows - ch);
                var free = true;
                for (var i = cx; i < cx + cw && free; i++) for (var j = cy; j < cy + ch; j++) if (taken[i, j]) { free = false; break; }
                if (!free) continue;
                for (var i = cx; i < cx + cw; i++) for (var j = cy; j < cy + ch; j++) taken[i, j] = true;
                used.Add(w.Type);
                widgets.Add(new(w.Type, cx, cy, cw, ch, CleanOptions(w.Type, w.Options)));
            }
            pages.Add(new(title, widgets, p.Shown));
        }
        if (!pages.Any(p => p.Shown)) pages[0] = pages[0] with { Shown = true };
        return new(pages, Clean(layout.Style), CleanLanguage(layout.Language), CleanSettings(layout.Settings));
    }

    /// <summary>Per-widget choices (which stat a gauge shows, which pair an exchange card follows); only the keys a type knows survive.</summary>
    public static readonly Dictionary<string, string[]> OptionKeys = new()
    {
        ["gauge"] = ["stat"], ["quotaring"] = ["kind"], ["push"] = ["name"], ["exchange"] = ["pair"], ["crypto"] = ["coin"], ["topprocs"] = ["by"],
    };

    internal static Dictionary<string, string>? CleanOptions(string type, Dictionary<string, string>? options)
    {
        if (options is null || !OptionKeys.TryGetValue(type, out var keys)) return null;
        var clean = new Dictionary<string, string>();
        foreach (var k in keys)
            if (options.TryGetValue(k, out var v) && v is not null)
            {
                v = v.Trim(); if (v.Length > 40) v = v[..40];
                if (v.Length > 0) clean[k] = v;
            }
        return clean.Count == 0 ? null : clean;
    }

    public static readonly string[] PrayerMethods = ["jakim", "mwl", "isna", "egypt", "karachi", "makkah"];

    /// <summary>Settings a phone can use: a place inside the globe, a known unit and method, lengths of 1–180 minutes, at most 8 calendars with http(s) addresses.</summary>
    internal static PanelSettings CleanSettings(PanelSettings? s)
    {
        if (s is null) return new(Calendars: [], Shortcuts: [], Rules: [], Nav: new(), Html: null, Bridge: new(), Zones: Templates.DefaultZones());
        PanelPlace? place = null;
        if (s.Place is { } p && double.IsFinite(p.Lat) && double.IsFinite(p.Lon) && p.Lat is >= -90 and <= 90 && p.Lon is >= -180 and <= 180)
        {
            var n = (p.Name ?? "").Trim(); if (n.Length > 60) n = n[..60];
            place = new(n.Length == 0 ? $"{p.Lat:0.##}, {p.Lon:0.##}" : n, Math.Round(p.Lat, 4), Math.Round(p.Lon, 4));
        }
        var calendars = new List<PanelCalendar>();
        foreach (var c in s.Calendars ?? [])
        {
            if (c?.Url is not { Length: > 0 and <= 2000 } url || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https")) continue;
            var n = (c.Name ?? "").Trim(); if (n.Length > 40) n = n[..40];
            calendars.Add(new(n.Length == 0 ? u.Host : n, u.ToString()));
            if (calendars.Count == 8) break;
        }
        return new(place, s.Units == "f" ? "f" : "c", PrayerMethods.Contains(s.Prayer) ? s.Prayer : "jakim",
            Math.Clamp(s.PomodoroWork, 1, 180), Math.Clamp(s.PomodoroShort, 1, 180), Math.Clamp(s.PomodoroLong, 1, 180), calendars, CleanShortcuts(s.Shortcuts), CleanRules(s.Rules), CleanNav(s.Nav),
            s.Html is { Length: > 0 and <= MaxHtml } html ? html : null, new(s.Bridge?.Clipboard == true, s.Bridge?.Notifications == true), CleanZones(s.Zones));
    }

    public static readonly string[] ShortcutKinds = ["app", "url", "media", "volume", "keys", "system"];

    /// <summary>At most 24 shortcuts of a known kind; an app is a plain name (no path, no leading dash), a web address starts with http(s), media and volume take a fixed word.</summary>
    internal static List<PanelShortcut> CleanShortcuts(List<PanelShortcut>? list)
    {
        var clean = new List<PanelShortcut>();
        foreach (var x in list ?? [])
        {
            if (x?.Kind is null || !ShortcutKinds.Contains(x.Kind)) continue;
            var label = (x.Label ?? "").Trim(); if (label.Length > 20) label = label[..20];
            var value = (x.Value ?? "").Trim();
            var ok = x.Kind switch
            {
                "app" => value.Length is > 0 and <= 60 && !value.StartsWith('-') && !value.Contains('/') && !value.Contains('\\'),
                "url" => value.Length <= 500 && Uri.TryCreate(value, UriKind.Absolute, out var u) && u.Scheme is "http" or "https",
                "media" => Media.Actions.Contains(value),
                "keys" => Keys.Parse(value) is not null,
                "system" => value is "lock" or "screenoff",
                _ => value is "up" or "down" or "mute" or "micmute",
            };
            if (!ok) continue;
            if (label.Length == 0) label = value.Length > 20 ? value[..20] : value;
            var app = (x.App ?? "").Trim(); if (app.Length > 60) app = app[..60];
            var icon = (x.Icon ?? "").Trim(); if (icon.Length > 8) icon = icon[..8];
            var color = x.Color is not null && Hex.IsMatch(x.Color) ? x.Color.ToLowerInvariant() : null;
            clean.Add(new(label, x.Kind, value, app.Length == 0 ? null : app, icon.Length == 0 ? null : icon, color));
            if (clean.Count == 24) break;
        }
        return clean;
    }

    public static readonly string[] RuleWhen = ["mic", "camera", "media", "app", "cpu", "battery", "event", "value"];
    public static readonly string[] RuleDo = ["notify", "page", "shortcut"];
    private static readonly Regex ValueCond = new(@"^[A-Za-z0-9_.-]{1,30}(=|>=|<=).{1,30}$", RegexOptions.Compiled);

    /// <summary>At most 20 rules with a known condition and action; numbers are kept between 1 and 100 (minutes up to 120).</summary>
    internal static List<PanelRule> CleanRules(List<PanelRule>? list)
    {
        var clean = new List<PanelRule>();
        foreach (var r in list ?? [])
        {
            if (r is null || !RuleWhen.Contains(r.When) || !RuleDo.Contains(r.Do)) continue;
            var name = (r.Name ?? "").Trim(); if (name.Length > 30) name = name[..30];
            var wv = (r.WhenValue ?? "").Trim(); var dv = (r.DoValue ?? "").Trim();
            if (wv.Length > 60) wv = wv[..60]; if (dv.Length > 80) dv = dv[..80];
            switch (r.When)
            {
                case "cpu": case "battery": wv = (int.TryParse(wv, out var n) ? Math.Clamp(n, 1, 100) : r.When == "cpu" ? 90 : 20).ToString(); break;
                case "event": wv = (int.TryParse(wv, out var m) ? Math.Clamp(m, 1, 120) : 10).ToString(); break;
                case "app": if (wv.Length == 0) continue; break;
                case "value": if (!ValueCond.IsMatch(wv)) continue; break;
                default: wv = ""; break;
            }
            if (r.Do == "shortcut") { if (!int.TryParse(dv, out var k) || k < 1 || k > 24) continue; dv = k.ToString(); }
            else if (dv.Length == 0) continue;
            clean.Add(new(name.Length == 0 ? r.When + " → " + r.Do : name, r.Enabled, r.When, wv, r.Do, dv));
            if (clean.Count == 20) break;
        }
        return clean;
    }

    /// <summary>At most 8 world clocks, each with a name and a time zone this computer knows; none given means the usual four.</summary>
    internal static List<PanelZone> CleanZones(List<PanelZone>? list)
    {
        if (list is null) return Templates.DefaultZones();
        var clean = new List<PanelZone>();
        foreach (var z in list)
        {
            if (z?.Tz is null) continue;
            try { TimeZoneInfo.FindSystemTimeZoneById(z.Tz.Trim()); } catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException) { continue; }
            var n = (z.Name ?? "").Trim(); if (n.Length > 24) n = n[..24];
            clean.Add(new(n.Length == 0 ? z.Tz.Trim() : n, z.Tz.Trim()));
            if (clean.Count == 8) break;
        }
        return clean;
    }

    internal static PanelNav CleanNav(PanelNav? n)
    {
        if (n is null) return new();
        int Pick(int v, int lo, int hi) => v <= 0 ? 0 : Math.Clamp(v, lo, hi);
        return new(Pick(n.AutoSwitch, 5, 600), Pick(n.IdleHome, 10, 3600), Pick(n.Standby, 1, 120));
    }

    private static string CleanLanguage(string? l) => l is "ms" or "en" or "auto" ? l : "en";

    private static PanelStyle Clean(PanelStyle? s)
    {
        var d = new PanelStyle();
        if (s is null) return d;
        string Color(string? v, string fallback) => v is not null && Hex.IsMatch(v) ? v.ToLowerInvariant() : fallback;
        var image = s.BgImage is { Length: > 0 and <= MaxImage } img && Image.IsMatch(img) ? img : null;
        var background = Backgrounds.Contains(s.Background) ? s.Background : d.Background;
        if (background == "custom" && image is null) background = d.Background;
        return new(
            Materials.Contains(s.Material) ? s.Material : d.Material,
            Math.Clamp(s.Radius, 0, 32),
            Color(s.Accent, d.Accent), Color(s.Cpu, d.Cpu), Color(s.Gpu, d.Gpu), Color(s.Ram, d.Ram), Color(s.Net, d.Net),
            background, Color(s.BgColor, d.BgColor), Color(s.BgColor2, d.BgColor2),
            background == "custom" ? image : null);
    }
}
