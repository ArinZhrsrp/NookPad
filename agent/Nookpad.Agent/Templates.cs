namespace Nookpad.Agent;

public sealed record PageTemplateInfo(string Id, string Title, string Icon, string Description, List<string> Widgets);
public sealed record SetupPage(string Template, bool Shown);
public sealed record SetupInfo(string Id, string Name, string Description, List<SetupPage> Pages);
public sealed record TemplateCatalog(List<PageTemplateInfo> Pages, List<SetupInfo> Setups);

/// <summary>
/// Ready-made pages and setups: a page template is one page of widgets (Home, AI quotas, System, Processes,
/// Shortcuts, Music, Clock, Focus, World…); a setup is a list of them, with shortcuts, applied as a new profile that keeps the
/// person's own look, language, place and calendars. Widgets Nookpad does not have yet are left out of a page.
/// </summary>
public static class Templates
{
    private static PanelWidget W(string type, int x, int y, int w, int h) => new(type, x, y, w, h);
    private static PanelWidget W(string type, int x, int y, int w, int h, string key, string value) => new(type, x, y, w, h, new Dictionary<string, string> { [key] = value });
    private static PanelShortcut S(string label, string kind, string value, string icon, string color, string? app = null) => new(label, kind, value, app, icon, color);

    private sealed record Page(string Id, string Title, string Icon, string Desc, PanelWidget[] Widgets);
    private sealed record Setup(string Id, string Name, string Desc, (string Template, bool Shown)[] Pages, Func<PanelSettings>? Settings = null);

    /// <summary>The starter shortcut keys for a Mac (same names, icons and colours).</summary>
    public static List<PanelShortcut> DefaultShortcuts() =>
    [
        S("Terminal", "app", "Terminal", "⌨️", "#4b5563"), S("Finder", "app", "Finder", "📁", "#e5b84b"), S("VS Code", "app", "Visual Studio Code", "📝", "#2f80ed"),
        S("Browser", "url", "https://github.com", "🌐", "#0ea5e9"), S("Spotify", "app", "Spotify", "🎧", "#1db954"), S("Calculator", "app", "Calculator", "🧮", "#64748b"),
        S("Settings", "app", "System Settings", "⚙️", "#94a3b8"), S("Activity Monitor", "app", "Activity Monitor", "📊", "#22c55e"),
        S("Mute", "volume", "mute", "🔇", "#f59e0b"), S("Screen Off", "system", "screenoff", "🌙", "#6366f1"), S("Lock", "system", "lock", "🔒", "#ef4444"),
    ];

    /// <summary>Nookpad's own extras on top of those (media keys, the microphone, a screenshot).</summary>
    public static List<PanelShortcut> StarterShortcuts() => WithExtras();

    private static List<PanelShortcut> WithExtras() =>
    [
        .. DefaultShortcuts(),
        S("Play / pause", "media", "playpause", "⏯️", "#8b5cf6"), S("Next", "media", "next", "⏭️", "#8b5cf6"), S("Previous", "media", "previous", "⏮️", "#8b5cf6"),
        S("Vol +", "volume", "up", "🔊", "#0ea5e9"), S("Vol −", "volume", "down", "🔉", "#0ea5e9"), S("Mic", "volume", "micmute", "🎙️", "#ef4444"),
        S("Screenshot", "keys", "cmd+shift+4", "📸", "#14b8a6"),
    ];

    public static List<PanelZone> DefaultZones() => [new("Kuala Lumpur", "Asia/Kuala_Lumpur"), new("London", "Europe/London"), new("New York", "America/New_York"), new("Tokyo", "Asia/Tokyo")];

    private static readonly Page[] Pages =
    [
        new("home", "Home", "🏠", "Clock, now playing and PC tiles.", [W("clock", 0, 0, 6, 3), W("music", 6, 0, 6, 3), W("cpu", 0, 3, 3, 3), W("gpu", 3, 3, 3, 3), W("ram", 6, 3, 3, 3), W("net", 9, 3, 3, 3)]),
        new("ai", "AI quotas", "🤖", "Claude usage limits and when they reset.", [W("claude", 0, 0, 12, 6)]),
        new("system", "System", "📈", "CPU, GPU, memory and network.", [W("cpu", 0, 0, 6, 3), W("gpu", 6, 0, 6, 3), W("ram", 0, 3, 6, 3), W("net", 6, 3, 6, 3)]),
        new("procs", "Processes", "🧮", "Heaviest apps, end one with two taps.", [W("processes", 0, 0, 12, 6)]),
        new("deck", "Shortcuts", "🎛️", "Stream Deck–style keys.", [W("shortcuts", 0, 0, 12, 6)]),
        new("music", "Music", "🎵", "Big now-playing card with clock and forecast.", [W("music", 0, 0, 7, 6), W("clock", 7, 0, 5, 3), W("forecast", 7, 3, 5, 3)]),
        new("clock", "Clock", "🕐", "Full-screen clock with world clocks.", [W("clock", 0, 0, 12, 4), W("worldclock", 0, 4, 12, 2)]),
        new("focus", "Focus", "🍅", "Pomodoro timer, note and clock.", [W("pomodoro", 0, 0, 6, 6), W("note", 6, 0, 6, 3), W("clock", 6, 3, 6, 3)]),
        new("world", "World", "🌍", "World clocks, forecast and calendar.", [W("worldclock", 0, 0, 4, 6), W("forecast", 4, 0, 4, 6), W("calendar", 8, 0, 4, 6)]),
        new("dashboard", "Dashboard", "🧭", "Gauges, clock, music and a few keys.", [W("clock", 0, 0, 4, 2), W("cpu", 4, 0, 2, 2), W("gpu", 6, 0, 2, 2), W("ram", 8, 0, 2, 2), W("net", 10, 0, 2, 2), W("music", 0, 2, 6, 4), W("shortcuts", 6, 2, 6, 4)]),
        new("ambient", "Ambient", "🌤️", "Analog clock, air quality, a quote and the week's weather.", [W("analog", 0, 0, 4, 3), W("air", 4, 0, 4, 3), W("quote", 8, 0, 4, 3), W("forecast", 0, 3, 12, 3)]),
        new("daily", "Daily", "✅", "Checklist, time progress, a quick timer, a stopwatch and a counter.", [W("checklist", 0, 0, 5, 6), W("progress", 5, 0, 7, 2), W("timer", 5, 2, 4, 4), W("counter", 9, 2, 3, 2), W("stopwatch", 9, 4, 3, 2)]),
        new("planner", "Planner", "🗓️", "Next event, the agenda, this month and a daily checklist.", [W("nextup", 0, 0, 4, 2), W("agenda", 0, 2, 4, 4), W("calendar", 4, 0, 4, 6), W("checklist", 8, 0, 4, 6)]),
        new("automation", "Automation", "⚡", "The on-air sign, batteries, your rules, the app console and the notice inbox.", [W("onair", 0, 0, 4, 3), W("batteries", 4, 0, 4, 3), W("rules", 8, 0, 4, 3), W("appconsole", 0, 3, 6, 3), W("inbox", 6, 3, 6, 3)]),
        new("weekend", "Weekend", "🛋️", "Weather for the days ahead, music, an analog clock and a quote.", [W("forecast", 0, 0, 6, 3), W("music", 6, 0, 6, 6), W("analog", 0, 3, 3, 3), W("quote", 3, 3, 3, 3)]),
        new("audio-deck", "Audio deck", "🔊", "Volume, microphone and the media keys.", [W("volume", 0, 0, 4, 6), W("mic", 4, 0, 4, 6), W("music", 8, 0, 4, 6)]),
        new("system-deck", "Computer controls", "💻", "Shortcuts, volume and the control deck.", [W("shortcuts", 0, 0, 6, 6), W("volume", 6, 0, 6, 3), W("deck", 6, 3, 6, 3)]),
        new("status", "Status", "📟", "Rings for CPU, memory and both Claude limits, the busiest apps and your rules.",
            [W("gauge", 0, 0, 3, 3, "stat", "cpu"), W("gauge", 3, 0, 3, 3, "stat", "ram"), W("quotaring", 6, 0, 3, 3, "kind", "session"), W("quotaring", 9, 0, 3, 3, "kind", "weekly"), W("topprocs", 0, 3, 6, 3), W("rules", 6, 3, 6, 3)]),
        new("breathe", "Breathe", "🫧", "A breathing guide with the sun and the moon.", [W("breathe", 0, 0, 6, 6), W("sun", 6, 0, 6, 3), W("moon", 6, 3, 3, 3), W("wordclock", 9, 3, 3, 3)]),
        new("nightstand", "Nightstand", "🛏️", "A big clock, this phone's battery, the moon and sunrise.", [W("clock", 0, 0, 8, 4), W("battery", 8, 0, 4, 3), W("moon", 8, 3, 4, 3), W("sun", 0, 4, 8, 2)]),
        new("news", "News", "📰", "Hacker News, a quote and the notice inbox.", [W("hackernews", 0, 0, 7, 6), W("quote", 7, 0, 5, 3), W("inbox", 7, 3, 5, 3)]),
        new("markets", "Markets", "💹", "Exchange rates and crypto prices, with the day's top stories.",
            [W("exchange", 0, 0, 4, 3, "pair", "USD/MYR"), W("exchange", 4, 0, 4, 3, "pair", "SGD/MYR"), W("crypto", 8, 0, 4, 3, "coin", "bitcoin"), W("crypto", 0, 3, 4, 3, "coin", "ethereum"), W("exchange", 4, 3, 4, 3, "pair", "EUR/MYR"), W("hackernews", 8, 3, 4, 3)]),
        // Nookpad's own pages
        new("meeting", "Meetings", "📹", "Mic and camera status, a one-tap mute, what is next and the volume.", [W("onair", 0, 0, 4, 3), W("mic", 4, 0, 4, 3), W("deck", 8, 0, 4, 3), W("nextup", 0, 3, 6, 3), W("volume", 6, 3, 6, 3)]),
        new("phone", "Phone", "📱", "The phone's next alarm and dictation.", [W("alarm", 0, 0, 6, 3), W("dictation", 6, 0, 6, 6), W("batteries", 0, 3, 6, 3)]),
        new("web", "Custom HTML", "🧩", "A blank page for your own HTML.", [W("html", 0, 0, 12, 6)]),
    ];

    // The default shows the same tiles on several pages; a Nookpad meter or player lives on one page only, so a bundle that has them
    // on Home and Music gets these variants (Home without the player, System with the device widgets instead of the meters)
    private static readonly Page[] Variants =
    [
        new("home-bundle", "Home", "🏠", "", [W("clock", 0, 0, 6, 3), W("forecast", 6, 0, 6, 3), W("cpu", 0, 3, 3, 3), W("gpu", 3, 3, 3, 3), W("ram", 6, 3, 3, 3), W("net", 9, 3, 3, 3)]),
        new("system-bundle", "System", "📈", "", [W("batteries", 0, 0, 4, 3), W("volume", 4, 0, 4, 3), W("mic", 8, 0, 4, 3), W("onair", 0, 3, 4, 3), W("air", 4, 3, 4, 3), W("appconsole", 8, 3, 4, 3)]),
    ];

    private static Page Find(string id) => Pages.Concat(Variants).First(x => x.Id == id);

    private static readonly Setup[] Setups =
    [
        new("default", "Default", "The pages Nookpad starts with: Home, AI quotas, System, Processes, Shortcuts and Music, with Focus and World ready but hidden; and its shortcut keys.",
            [("home-bundle", true), ("ai", true), ("system-bundle", true), ("procs", true), ("deck", true), ("music", true), ("focus", false), ("world", false)],
            () => new(Shortcuts: WithExtras(), Nav: new(0, 90, 0))),
        new("nookpad", "Nookpad classic", "PC, Windows, Tabs and AI: the first Nookpad panel.", [], null),
        new("work", "Work day", "Home, AI quotas, Planner, Focus and Shortcuts.", [("home-bundle", true), ("ai", true), ("planner", true), ("focus", true), ("deck", true)], () => new(Shortcuts: WithExtras())),
        new("calm", "Calm desk", "Clock, Ambient, World and Weekend, with a dim clock after 5 minutes idle.", [("clock", true), ("ambient", true), ("world", true), ("weekend", true)], () => new(Nav: new(0, 0, 5))),
        new("meetings", "Meetings", "Mic and camera status, a one-tap mute and a rule that tells you when the microphone is on.", [("meeting", true), ("audio-deck", true)],
            () => new(Rules: [new("Mic open", true, "mic", "", "notify", "The microphone is on")])),
        new("nightstand", "Nightstand", "A big clock for the bedside table, a breathing guide, and the screen dims after 5 minutes idle.", [("nightstand", true), ("breathe", true)], () => new(Nav: new(0, 0, 5))),
        new("monitor", "Monitor", "Status rings, the busiest apps, your rules and the notice inbox.", [("status", true), ("automation", true)], null),
        new("news", "News and markets", "Hacker News, exchange rates and crypto prices.", [("news", true), ("markets", true)], null),
        new("control", "Control deck", "A big board of shortcut keys and computer controls.", [("deck", true), ("system-deck", true), ("automation", true)], () => new(Shortcuts: WithExtras())),
    ];

    public static TemplateCatalog Catalog() => new(
        Pages.Select(p => new PageTemplateInfo(p.Id, p.Title, p.Icon, p.Desc, p.Widgets.Select(w => w.Type).ToList())).ToList(),
        Setups.Select(s => new SetupInfo(s.Id, s.Name, s.Desc, s.Pages.Select(p => new SetupPage(Find(p.Template).Title, p.Shown)).ToList())).ToList());

    private static PanelPage Build(Page p, bool shown = true) => new(p.Title, [.. p.Widgets], shown);

    /// <summary>A setup on top of what the person already set (look, language, place, calendars, bridge). Null for an unknown id.</summary>
    public static PanelLayout? ApplySetup(string id, PanelLayout current)
    {
        var d = Setups.FirstOrDefault(t => t.Id == id);
        if (d is null) return null;
        var pages = d.Id == "nookpad" ? PanelLayouts.Classic().Pages : d.Pages.Select(p => Build(Find(p.Template), p.Shown)).ToList();
        var cur = current.Settings ?? new();
        var t = d.Settings?.Invoke();
        var settings = cur with { Shortcuts = t?.Shortcuts ?? cur.Shortcuts, Rules = t?.Rules ?? cur.Rules, Nav = t?.Nav ?? cur.Nav };
        return PanelLayouts.Normalize(current with { Pages = pages, Settings = settings });
    }

    /// <summary>Adds one page template to the end of the layout. Widgets that may only exist once and are already used are left out (counted in Dropped).</summary>
    public static (PanelLayout? Layout, int Dropped) AddPage(string id, PanelLayout current)
    {
        var p = Pages.FirstOrDefault(x => x.Id == id);
        if (p is null || current.Pages.Count >= PanelLayouts.MaxPages) return (null, 0);
        var next = PanelLayouts.Normalize(current with { Pages = [.. current.Pages, Build(p)] });
        var kept = next.Pages.Count == current.Pages.Count + 1 ? next.Pages[^1].Widgets.Count : 0;
        return (next, p.Widgets.Length - kept);
    }
}
