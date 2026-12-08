using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;

namespace Nookpad.Agent;

/// <summary>
/// Windows by monitor on macOS.
///  - Monitors: CoreGraphics (their names from NSScreen, read through osascript once a minute).
///  - Windows: CoreGraphics' on-screen window list, front to back, with titles from Accessibility (the list itself only
///    carries titles with the Screen Recording permission). Read in-process, so a phone refreshing every few seconds
///    starts no helper.
///  - Moving a window: Accessibility (AXPosition / AXSize), in-process. It fills the new monitor between the menu bar and
///    the Dock (as Window › Fill does), without going full screen.
///  - Browser tabs (Chrome, Edge, Brave): listed and shown through their AppleScript dictionary (Browser tabs widget).
/// Accessibility must be allowed for Nookpad (System Settings › Privacy & Security › Accessibility).
/// </summary>
internal sealed class MacWindowMover : IWindowMover
{
    private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const string ApplicationServices = "/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices";
    private const uint Utf8 = 0x08000100;
    private const int MenuBar = 25; // what macOS keeps at the top of the main display

    private static readonly HashSet<string> NotWindows = new(StringComparer.Ordinal)
    {
        "Window Server", "Dock", "Control Center", "Notification Center", "SystemUIServer", "WindowManager", "Spotlight",
        "TextInputMenuAgent", "Wallpaper", "loginwindow", "screencaptureui",
    };

    [StructLayout(LayoutKind.Sequential)] private struct CGPoint { public double X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct CGSize { public double W, H; }
    [StructLayout(LayoutKind.Sequential)] private struct CGRect { public double X, Y, W, H; }

    [DllImport(CoreGraphics)] private static extern nint CGWindowListCopyWindowInfo(uint option, uint relativeToWindow);
    [DllImport(CoreGraphics)] [return: MarshalAs(UnmanagedType.I1)] private static extern bool CGRectMakeWithDictionaryRepresentation(nint dict, out CGRect rect);
    [DllImport(CoreGraphics)] private static extern int CGGetActiveDisplayList(uint max, [Out] uint[] displays, out uint count);
    [DllImport(CoreGraphics)] private static extern CGRect CGDisplayBounds(uint display);
    [DllImport(CoreGraphics)] private static extern uint CGMainDisplayID();
    [DllImport(CoreGraphics)] private static extern int CGDisplayIsBuiltin(uint display);

    [DllImport(CoreFoundation)] private static extern nint CFStringCreateWithCString(nint alloc, [MarshalAs(UnmanagedType.LPUTF8Str)] string text, uint encoding);
    [DllImport(CoreFoundation)] [return: MarshalAs(UnmanagedType.I1)] private static extern bool CFStringGetCString(nint value, byte[] buffer, nint size, uint encoding);
    [DllImport(CoreFoundation)] private static extern nint CFArrayGetCount(nint array);
    [DllImport(CoreFoundation)] private static extern nint CFArrayGetValueAtIndex(nint array, nint index);
    [DllImport(CoreFoundation)] private static extern nint CFDictionaryGetValue(nint dict, nint key);
    [DllImport(CoreFoundation, EntryPoint = "CFNumberGetValue")] [return: MarshalAs(UnmanagedType.I1)] private static extern bool CFNumberGetLong(nint number, int type, out long value);
    [DllImport(CoreFoundation, EntryPoint = "CFNumberGetValue")] [return: MarshalAs(UnmanagedType.I1)] private static extern bool CFNumberGetDouble(nint number, int type, out double value);
    [DllImport(CoreFoundation)] private static extern nuint CFGetTypeID(nint value);
    [DllImport(CoreFoundation)] private static extern nuint CFStringGetTypeID();
    [DllImport(CoreFoundation)] private static extern void CFRelease(nint value);
    [DllImport(CoreFoundation)] private static extern nuint CFBooleanGetTypeID();
    [DllImport(CoreFoundation)] [return: MarshalAs(UnmanagedType.I1)] private static extern bool CFBooleanGetValue(nint value);

    [DllImport(ApplicationServices)] private static extern byte AXIsProcessTrusted();
    [DllImport(ApplicationServices)] private static extern nint AXUIElementCreateApplication(int pid);
    [DllImport(ApplicationServices)] private static extern int AXUIElementCopyAttributeValue(nint element, nint attribute, out nint value);
    [DllImport(ApplicationServices)] private static extern int AXUIElementSetAttributeValue(nint element, nint attribute, nint value);
    [DllImport(ApplicationServices)] private static extern int AXUIElementSetMessagingTimeout(nint element, float seconds);
    [DllImport(ApplicationServices)] private static extern int AXUIElementPerformAction(nint element, nint action);
    [DllImport(ApplicationServices, EntryPoint = "AXValueGetValue")] [return: MarshalAs(UnmanagedType.I1)] private static extern bool AXValueGetPoint(nint value, int type, out CGPoint point);
    [DllImport(ApplicationServices, EntryPoint = "AXValueGetValue")] [return: MarshalAs(UnmanagedType.I1)] private static extern bool AXValueGetSize(nint value, int type, out CGSize size);
    [DllImport(ApplicationServices, EntryPoint = "AXValueCreate")] private static extern nint AXValueCreatePoint(int type, ref CGPoint point);
    [DllImport(ApplicationServices, EntryPoint = "AXValueCreate")] private static extern nint AXValueCreateSize(int type, ref CGSize size);

    private const int AXPointType = 1, AXSizeType = 2;
    private const int SInt64 = 4, Float64 = 13;
    private const uint OnScreenOnly = 1, ExcludeDesktop = 16;

    // CFStrings made once and kept for the life of the agent
    private static readonly nint KNumber = Cf("kCGWindowNumber"), KPid = Cf("kCGWindowOwnerPID"), KOwner = Cf("kCGWindowOwnerName"),
        KName = Cf("kCGWindowName"), KLayer = Cf("kCGWindowLayer"), KBounds = Cf("kCGWindowBounds"), KAlpha = Cf("kCGWindowAlpha"),
        AXWindows = Cf("AXWindows"), AXTitle = Cf("AXTitle"), AXPosition = Cf("AXPosition"), AXSize = Cf("AXSize"),
        AXMinimized = Cf("AXMinimized"), AXFullScreen = Cf("AXFullScreen"),
        AXRaise = Cf("AXRaise"), AXMain = Cf("AXMain"), AXFrontmost = Cf("AXFrontmost"), AXHidden = Cf("AXHidden"), AXSubrole = Cf("AXSubrole"),
        AXCloseButton = Cf("AXCloseButton"), AXPress = Cf("AXPress");
    // kCFBooleanTrue is an exported constant (a pointer to the CFBoolean), not a function
    private static readonly nint CfTrue = Marshal.ReadIntPtr(NativeLibrary.GetExport(NativeLibrary.Load(CoreFoundation), "kCFBooleanTrue"));
    private static readonly nint CfFalse = Marshal.ReadIntPtr(NativeLibrary.GetExport(NativeLibrary.Load(CoreFoundation), "kCFBooleanFalse"));

    private readonly Lock _gate = new();
    private (long At, Dictionary<string, (string? Name, (int X, int Y, int W, int H)? Usable)> Screens)? _screens;
    private readonly Func<string, string[], int, string?> _osa; // osascript: the monitors' names, and browser tabs

    public MacWindowMover(Func<string, string[], int, string?>? osa = null) =>
        _osa = osa ?? ((script, args, timeout) => Sh.RunWithTimeout(timeout, "osascript", ["-l", "JavaScript", "-e", script, .. args]));

    // ---------------------------------------------------------------- list

    public DeskWindows List()
    {
        try
        {
            var displays = Displays();
            if (displays.Count == 0) return new(false, "macOS listed no monitors", [], []);
            var trusted = AXIsProcessTrusted() != 0;
            var raw = RawWindows();
            var titles = new Dictionary<int, List<(string? Title, CGRect Frame)>>();
            if (trusted)
                foreach (var pid in raw.Select(r => r.Pid).Distinct()) titles[pid] = AxWindows(pid).Select(a => (a.Title, a.Frame)).ToList();
            var windows = new List<DeskWindow>();
            foreach (var r in raw)
            {
                var title = r.Title;
                if (string.IsNullOrEmpty(title) && titles.TryGetValue(r.Pid, out var list)) title = list.FirstOrDefault(a => Same(a.Frame, r.Frame)).Title;
                var d = WindowMover.DisplayOf(displays, (int)r.Frame.X, (int)r.Frame.Y, (int)r.Frame.W, (int)r.Frame.H);
                if (d is null) continue;
                windows.Add(new(r.Number.ToString(), r.Owner, string.IsNullOrWhiteSpace(title) ? null : title, d.Id,
                    (int)r.Frame.X, (int)r.Frame.Y, (int)r.Frame.W, (int)r.Frame.H));
            }
            if (trusted) windows.AddRange(Elsewhere(displays, raw));
            return new(true, trusted ? null : "Allow Nookpad in System Settings › Privacy & Security › Accessibility to see titles and move windows",
                displays, windows);
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { return new(false, "Windows by monitor needs macOS", [], []); }
    }

    /// <summary>
    /// The windows that are open but not showing, so the phone can switch to them too: minimized windows, the windows of
    /// hidden apps, and every other app in the Dock that has no window here (its windows are on another desktop, which
    /// Accessibility cannot see, or it has none). Only apps with a Dock icon count, not menu bar helpers.
    /// </summary>
    private static List<DeskWindow> Elsewhere(List<DeskDisplay> displays, List<Raw> raw)
    {
        var list = new List<DeskWindow>();
        var main = displays.FirstOrDefault(d => d.Main) ?? displays[0];
        var apps = ParseApps(Sh.Run("lsappinfo", "list") ?? "");
        var away = new List<DeskWindow>();
        foreach (var (pid, name) in apps)
        {
            if (pid == Environment.ProcessId || NotWindows.Contains(name)) continue;
            var showing = raw.Where(r => r.Pid == pid).ToList();
            var app = AXUIElementCreateApplication(pid);
            if (app == 0) continue;
            var added = false;
            try
            {
                AXUIElementSetMessagingTimeout(app, 0.25f);
                var hidden = Bool(app, AXHidden) == true;
                if (AXUIElementCopyAttributeValue(app, AXWindows, out var array) == 0 && array != 0)
                    try
                    {
                        var count = CFArrayGetCount(array);
                        for (nint i = 0; i < count; i++)
                        {
                            var w = CFArrayGetValueAtIndex(array, i);
                            if (Frame(w) is not { } f || showing.Any(r => Same(r.Frame, f))) continue;
                            if (AxText(w, AXSubrole) != "AXStandardWindow") continue;
                            var state = Bool(w, AXMinimized) == true ? "minimized" : hidden ? "hidden" : null;
                            if (state is null) continue;
                            var d = WindowMover.DisplayOf(displays, (int)f.X, (int)f.Y, (int)f.W, (int)f.H) ?? main;
                            var title = AxText(w, AXTitle);
                            list.Add(new($"ax:{pid}:{(int)f.X},{(int)f.Y},{(int)f.W},{(int)f.H}", name, string.IsNullOrWhiteSpace(title) ? null : title,
                                d.Id, (int)f.X, (int)f.Y, (int)f.W, (int)f.H, state));
                            added = true;
                        }
                    }
                    finally { CFRelease(array); }
            }
            finally { CFRelease(app); }
            if (showing.Count == 0 && !added) away.Add(new($"app:{pid}", name, null, main.Id, main.X, main.Y, 0, 0, "away"));
        }
        list.AddRange(away.OrderBy(a => a.App, StringComparer.CurrentCultureIgnoreCase));
        return list;
    }

    /// <summary>The apps with a Dock icon (type "Foreground") in `lsappinfo list`: pid and name.</summary>
    internal static List<(int Pid, string Name)> ParseApps(string text)
    {
        var apps = new List<(int, string)>();
        string? name = null;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            var head = System.Text.RegularExpressions.Regex.Match(line, "^\\d+\\) \"(.*)\" ASN:");
            if (head.Success) { name = head.Groups[1].Value; continue; }
            var info = System.Text.RegularExpressions.Regex.Match(line, "^pid = (\\d+) .*type=\"Foreground\"");
            if (info.Success && name is { Length: > 0 }) { apps.Add((int.Parse(info.Groups[1].Value), name)); name = null; }
        }
        return apps;
    }

    private List<DeskDisplay> Displays() => Displays(out _);

    /// <summary>
    /// The monitors, and for each (by id) the area windows can use: the screen less the menu bar and the Dock, which is
    /// what a window filling the monitor covers. <paramref name="fresh"/>: read macOS again (the Dock may have moved or
    /// been hidden since).
    /// </summary>
    private List<DeskDisplay> Displays(out Dictionary<string, (int X, int Y, int W, int H)> usable, bool fresh = false)
    {
        usable = [];
        var ids = new uint[16];
        if (CGGetActiveDisplayList((uint)ids.Length, ids, out var count) != 0) return [];
        var main = CGMainDisplayID();
        var screens = Screens(fresh);
        var list = new List<DeskDisplay>();
        var external = 0;
        foreach (var id in ids.Take((int)count))
        {
            var b = CGDisplayBounds(id);
            var key = $"{(int)b.W}x{(int)b.H}@{(int)b.X}";
            var builtin = CGDisplayIsBuiltin(id) != 0;
            var screen = screens.GetValueOrDefault(key);
            var name = screen.Name ?? (builtin ? "Built-in display" : $"External display {++external}");
            list.Add(new(id.ToString(), name, id == main, (int)b.X, (int)b.Y, (int)b.W, (int)b.H));
            // without macOS's answer: the whole screen, less the menu bar on the main one
            usable[id.ToString()] = screen.Usable ?? ((int)b.X, (int)b.Y + (id == main ? MenuBar : 0), (int)b.W, (int)b.H - (id == main ? MenuBar : 0));
        }
        // as they stand on the desk (System Settings › Displays › Arrange): left to right, then top to bottom
        return [.. list.OrderBy(d => d.X).ThenBy(d => d.Y)];
    }

    /// <summary>
    /// Each screen's own name ("Built-in Retina Display", "DELL U2720Q") and the area windows can use on it (NSScreen's
    /// visibleFrame, turned into top-left coordinates), by size and left edge. Read through osascript once a minute.
    /// </summary>
    private Dictionary<string, (string? Name, (int X, int Y, int W, int H)? Usable)> Screens(bool fresh)
    {
        lock (_gate)
            if (!fresh && _screens is { } n && Environment.TickCount64 - n.At < 60_000) return n.Screens;
        var screens = new Dictionary<string, (string?, (int, int, int, int)?)>();
        var output = _osa("""
            ObjC.import('AppKit');
            const s = $.NSScreen.screens; const out = [];
            for (let i = 0; i < s.count; i++) { const sc = s.objectAtIndex(i); const f = sc.frame, v = sc.visibleFrame;
              out.push({ name: ObjC.unwrap(sc.localizedName), w: f.size.width, h: f.size.height, x: f.origin.x,
                vx: v.origin.x, vy: v.origin.y, vw: v.size.width, vh: v.size.height }); }
            JSON.stringify(out);
            """, [], 4000);
        try
        {
            var all = JsonNode.Parse(output ?? "[]")?.AsArray() ?? [];
            // AppKit counts up from the bottom of the main screen (the first one); windows count down from its top
            var mainHeight = all.Count > 0 ? all[0]!["h"]!.GetValue<double>() : 0;
            foreach (var s in all)
            {
                double D(string k) => s![k]!.GetValue<double>();
                var key = $"{(int)D("w")}x{(int)D("h")}@{(int)D("x")}";
                screens[key] = (s?["name"]?.GetValue<string>() is { Length: > 0 } name ? name : null,
                    ((int)D("vx"), (int)(mainHeight - (D("vy") + D("vh"))), (int)D("vw"), (int)D("vh")));
            }
        }
        catch (Exception) { /* generic names and whole screens then */ }
        lock (_gate) _screens = (Environment.TickCount64, screens);
        return screens;
    }

    private record struct Raw(uint Number, int Pid, string Owner, string? Title, CGRect Frame);

    /// <summary>Ordinary app windows on screen, front to back.</summary>
    private static List<Raw> RawWindows()
    {
        var list = new List<Raw>();
        var array = CGWindowListCopyWindowInfo(OnScreenOnly | ExcludeDesktop, 0);
        if (array == 0) return list;
        try
        {
            var count = CFArrayGetCount(array);
            for (nint i = 0; i < count; i++)
            {
                var d = CFArrayGetValueAtIndex(array, i);
                if (Long(d, KLayer) != 0) continue;                         // menus, the Dock, overlays
                if (Double(d, KAlpha) is { } alpha && alpha <= 0) continue;  // invisible helpers
                var owner = Text(CFDictionaryGetValue(d, KOwner)) ?? "";
                if (owner.Length == 0 || NotWindows.Contains(owner)) continue;
                var bounds = CFDictionaryGetValue(d, KBounds);
                if (bounds == 0 || !CGRectMakeWithDictionaryRepresentation(bounds, out var frame)) continue;
                if (frame.W < 120 || frame.H < 80) continue;                // badges, tooltips, the notch's helpers
                if (Long(d, KNumber) is not { } number || Long(d, KPid) is not { } pid) continue;
                list.Add(new((uint)number, (int)pid, owner, Text(CFDictionaryGetValue(d, KName)), frame));
            }
        }
        finally { CFRelease(array); }
        return list;
    }

    // ---------------------------------------------------------------- move

    public string? Move(string window, string display)
    {
        if (!uint.TryParse(window, out var number)) return "Unknown window";
        if (AXIsProcessTrusted() == 0) { MacAccessibility.OpenSettings(); return "Allow Nookpad in System Settings › Privacy & Security › Accessibility"; }
        var displays = Displays(out var usable, fresh: true);
        if (displays.FirstOrDefault(d => d.Id == display) is not { } to) return "That monitor is not connected";
        if (RawWindows().FirstOrDefault(r => r.Number == number) is not { Owner: not null } raw || raw.Pid == 0) return "The window is gone";
        var from = WindowMover.DisplayOf(displays, (int)raw.Frame.X, (int)raw.Frame.Y, (int)raw.Frame.W, (int)raw.Frame.H);
        if (from is null) return "The window is gone";
        if (from.Id == to.Id) return null;
        var app = AXUIElementCreateApplication(raw.Pid);
        if (app == 0) return "The app does not answer";
        try
        {
            AXUIElementSetMessagingTimeout(app, 1f);
            var target = AxWindowElements(app).FirstOrDefault(a => Same(a.Frame, raw.Frame));
            if (target.Element == 0) return "macOS would not let Nookpad move this window";
            if (Bool(target.Element, AXFullScreen) == true) return "Leave full screen first: a full-screen window has its own space";
            // the window fills the monitor's usable area (as Window › Fill does): not full screen, so it stays an ordinary
            // window between the menu bar and the Dock
            var (x, y, w, h) = usable[to.Id];
            // move first, then size: a window grown to the new monitor's size while still on the old, smaller one would be
            // clipped by macOS. Some apps resize themselves when they reach a monitor with another scale (Chrome going
            // onto a Retina screen), so the size is checked after the move and set again, then the position once more.
            if (w < raw.Frame.W || h < raw.Frame.H) SetSize(target.Element, Math.Min(w, (int)raw.Frame.W), Math.Min(h, (int)raw.Frame.H));
            if (!SetPosition(target.Element, x, y)) return "macOS would not let Nookpad move this window";
            SetSize(target.Element, w, h);
            Thread.Sleep(120);
            if (Frame(target.Element) is not { } now || Math.Abs(now.W - w) > 2 || Math.Abs(now.H - h) > 2)
            {
                SetSize(target.Element, w, h);
                SetPosition(target.Element, x, y);
            }
            // in front on its new monitor, not behind the windows already there: the window on top of its app, and the
            // app in front (as a click on the window would do)
            AXUIElementPerformAction(target.Element, AXRaise);
            AXUIElementSetAttributeValue(target.Element, AXMain, CfTrue);
            AXUIElementSetAttributeValue(app, AXFrontmost, CfTrue);
            return null;
        }
        finally
        {
            foreach (var e in _held) CFRelease(e);
            _held.Clear();
            CFRelease(app);
        }
    }

    public string? Raise(string window)
    {
        if (window.StartsWith("app:", StringComparison.Ordinal) || window.StartsWith("ax:", StringComparison.Ordinal)) return RaiseElsewhere(window);
        if (!uint.TryParse(window, out var number)) return "Unknown window";
        if (AXIsProcessTrusted() == 0) { MacAccessibility.OpenSettings(); return "Allow Nookpad in System Settings › Privacy & Security › Accessibility"; }
        if (RawWindows().FirstOrDefault(r => r.Number == number) is not { Owner: not null } raw || raw.Pid == 0) return "The window is gone";
        var app = AXUIElementCreateApplication(raw.Pid);
        if (app == 0) return "The app does not answer";
        try
        {
            AXUIElementSetMessagingTimeout(app, 1f);
            var target = AxWindowElements(app).FirstOrDefault(a => Same(a.Frame, raw.Frame));
            if (target.Element == 0) return "macOS would not let Nookpad bring this window forward";
            AXUIElementPerformAction(target.Element, AXRaise);
            AXUIElementSetAttributeValue(target.Element, AXMain, CfTrue);
            AXUIElementSetAttributeValue(app, AXFrontmost, CfTrue);
            return null;
        }
        finally
        {
            foreach (var e in _held) CFRelease(e);
            _held.Clear();
            CFRelease(app);
        }
    }

    /// <summary>
    /// A window that is not showing: "ax:pid:x,y,w,h" (minimized, or its app hidden) comes back and to the front;
    /// "app:pid" opens the app as a click on its Dock icon does, which goes to the desktop holding its windows.
    /// </summary>
    private string? RaiseElsewhere(string id)
    {
        var parts = id.Split(':');
        if (parts.Length < 2 || !int.TryParse(parts[1], out var pid) || pid <= 0) return "Unknown window";
        if (parts[0] == "app")
        {
            var path = Sh.Run("lsappinfo", "info", "-only", "bundlepath", pid.ToString());
            var bundle = path is null ? null : System.Text.RegularExpressions.Regex.Match(path, "=\"(.+\\.app)\"") is { Success: true } m ? m.Groups[1].Value : null;
            if (bundle is null) return "The app is not running any more";
            return Sh.RunWithTimeout(5000, "open", bundle) is null ? "macOS would not open the app" : null;
        }
        if (AXIsProcessTrusted() == 0) { MacAccessibility.OpenSettings(); return "Allow Nookpad in System Settings › Privacy & Security › Accessibility"; }
        var f = parts.Length == 3 ? parts[2].Split(',') : [];
        if (f.Length != 4 || !f.All(v => int.TryParse(v, out _))) return "Unknown window";
        var frame = new CGRect { X = int.Parse(f[0]), Y = int.Parse(f[1]), W = int.Parse(f[2]), H = int.Parse(f[3]) };
        var app = AXUIElementCreateApplication(pid);
        if (app == 0) return "The app does not answer";
        try
        {
            AXUIElementSetMessagingTimeout(app, 1f);
            AXUIElementSetAttributeValue(app, AXHidden, CfFalse);
            var target = AxWindowElements(app).FirstOrDefault(a => Same(a.Frame, frame));
            if (target.Element == 0) return "The window is gone";
            AXUIElementSetAttributeValue(target.Element, AXMinimized, CfFalse);
            AXUIElementPerformAction(target.Element, AXRaise);
            AXUIElementSetAttributeValue(target.Element, AXMain, CfTrue);
            AXUIElementSetAttributeValue(app, AXFrontmost, CfTrue);
            return null;
        }
        finally
        {
            foreach (var e in _held) CFRelease(e);
            _held.Clear();
            CFRelease(app);
        }
    }

    /// <summary>
    /// Presses the window's own close button, as a click on it would: the app decides (it may ask to save first).
    /// An app with no window here ("app:pid") is not closed: quitting an app is left to the person at the computer.
    /// </summary>
    public string? Close(string window)
    {
        if (window.StartsWith("app:", StringComparison.Ordinal)) return "Open the app first: Nookpad closes windows, not apps";
        if (AXIsProcessTrusted() == 0) { MacAccessibility.OpenSettings(); return "Allow Nookpad in System Settings › Privacy & Security › Accessibility"; }
        int pid; CGRect frame;
        if (window.StartsWith("ax:", StringComparison.Ordinal))
        {
            var parts = window.Split(':');
            var f = parts.Length == 3 ? parts[2].Split(',') : [];
            if (parts.Length != 3 || !int.TryParse(parts[1], out pid) || f.Length != 4 || !f.All(v => int.TryParse(v, out _))) return "Unknown window";
            frame = new CGRect { X = int.Parse(f[0]), Y = int.Parse(f[1]), W = int.Parse(f[2]), H = int.Parse(f[3]) };
        }
        else
        {
            if (!uint.TryParse(window, out var number)) return "Unknown window";
            if (RawWindows().FirstOrDefault(r => r.Number == number) is not { Owner: not null } raw || raw.Pid == 0) return "The window is gone";
            (pid, frame) = (raw.Pid, raw.Frame);
        }
        var app = AXUIElementCreateApplication(pid);
        if (app == 0) return "The app does not answer";
        try
        {
            AXUIElementSetMessagingTimeout(app, 1f);
            var target = AxWindowElements(app).FirstOrDefault(a => Same(a.Frame, frame));
            if (target.Element == 0) return "The window is gone";
            if (AXUIElementCopyAttributeValue(target.Element, AXCloseButton, out var button) != 0 || button == 0) return "This window has no close button";
            try { return AXUIElementPerformAction(button, AXPress) == 0 ? null : "macOS would not let Nookpad close this window"; }
            finally { CFRelease(button); }
        }
        finally
        {
            foreach (var e in _held) CFRelease(e);
            _held.Clear();
            CFRelease(app);
        }
    }

    // NSRunningApplication (AppKit) quits an app the way the Dock's Quit and Force Quit do, with no Automation prompt
    private const string ObjC = "/usr/lib/libobjc.A.dylib";
    [DllImport(ObjC)] private static extern nint objc_getClass(string name);
    [DllImport(ObjC)] private static extern nint sel_registerName(string name);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern nint SendInt(nint receiver, nint selector, int value);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] [return: MarshalAs(UnmanagedType.I1)] private static extern bool SendBool(nint receiver, nint selector);
    [DllImport(ObjC)] private static extern nint objc_autoreleasePoolPush();
    [DllImport(ObjC)] private static extern void objc_autoreleasePoolPop(nint pool);
    private static readonly Lazy<bool> AppKit = new(() => NativeLibrary.TryLoad("/System/Library/Frameworks/AppKit.framework/AppKit", out _));

    public QuitResult Quit(string window, bool force)
    {
        int pid;
        if (window.StartsWith("app:", StringComparison.Ordinal) || window.StartsWith("ax:", StringComparison.Ordinal))
        {
            if (!int.TryParse(window.Split(':')[1], out pid)) return new("Unknown window", false, null);
        }
        else if (uint.TryParse(window, out var number) && RawWindows().FirstOrDefault(r => r.Number == number) is { Pid: > 0 } raw) pid = raw.Pid;
        else return new("The window is gone", false, null);
        // only an app with a Dock icon, never Nookpad itself
        var app = ParseApps(Sh.Run("lsappinfo", "list") ?? "").FirstOrDefault(a => a.Pid == pid);
        if (app.Pid == 0 || pid == Environment.ProcessId) return new("Only an app in the Dock can be quit from the phone", false, null);
        if (!AppKit.Value) return new("macOS would not let Nookpad quit apps", false, app.Name);
        var pool = objc_autoreleasePoolPush();
        try
        {
            var running = SendInt(objc_getClass("NSRunningApplication"), sel_registerName("runningApplicationWithProcessIdentifier:"), pid);
            if (running == 0) return new(null, false, app.Name);
            if (!SendBool(running, sel_registerName(force ? "forceTerminate" : "terminate")) && !force)
                return new($"{app.Name} would not quit", true, app.Name);
        }
        finally { objc_autoreleasePoolPop(pool); }
        return new(null, !WindowMover.Ended(pid, force ? 2000 : 2500), app.Name);
    }

    private readonly List<nint> _held = []; // the AXWindows array of the window being moved, released after the move

    private static bool SetPosition(nint window, int x, int y)
    {
        var p = new CGPoint { X = x, Y = y };
        var value = AXValueCreatePoint(AXPointType, ref p);
        try { return AXUIElementSetAttributeValue(window, AXPosition, value) == 0; }
        finally { CFRelease(value); }
    }

    private static bool SetSize(nint window, int w, int h)
    {
        var s = new CGSize { W = w, H = h };
        var value = AXValueCreateSize(AXSizeType, ref s);
        try { return AXUIElementSetAttributeValue(window, AXSize, value) == 0; }
        finally { CFRelease(value); }
    }

    // ---------------------------------------------------------------- Accessibility helpers

    /// <summary>An app's windows with their titles and frames; everything is released before returning.</summary>
    private static List<(string? Title, CGRect Frame)> AxWindows(int pid)
    {
        var result = new List<(string?, CGRect)>();
        var app = AXUIElementCreateApplication(pid);
        if (app == 0) return result;
        try
        {
            AXUIElementSetMessagingTimeout(app, 0.25f); // a hung app must not hold up the list
            if (AXUIElementCopyAttributeValue(app, AXWindows, out var array) != 0 || array == 0) return result;
            try
            {
                var count = CFArrayGetCount(array);
                for (nint i = 0; i < count; i++)
                {
                    var w = CFArrayGetValueAtIndex(array, i);
                    if (Frame(w) is { } f) result.Add((AxText(w, AXTitle), f));
                }
            }
            finally { CFRelease(array); }
        }
        finally { CFRelease(app); }
        return result;
    }

    /// <summary>The app's window elements, kept alive (in <see cref="_held"/>) until the caller's move is done.</summary>
    private List<(nint Element, CGRect Frame)> AxWindowElements(nint app)
    {
        var result = new List<(nint, CGRect)>();
        if (AXUIElementCopyAttributeValue(app, AXWindows, out var array) != 0 || array == 0) return result;
        _held.Add(array);
        var count = CFArrayGetCount(array);
        for (nint i = 0; i < count; i++)
        {
            var w = CFArrayGetValueAtIndex(array, i);
            if (Frame(w) is { } f) result.Add((w, f));
        }
        return result;
    }

    private static CGRect? Frame(nint window)
    {
        if (AXUIElementCopyAttributeValue(window, AXPosition, out var pos) != 0 || pos == 0) return null;
        try
        {
            if (AXUIElementCopyAttributeValue(window, AXSize, out var size) != 0 || size == 0) return null;
            try
            {
                return AXValueGetPoint(pos, AXPointType, out var p) && AXValueGetSize(size, AXSizeType, out var s)
                    ? new CGRect { X = p.X, Y = p.Y, W = s.W, H = s.H } : null;
            }
            finally { CFRelease(size); }
        }
        finally { CFRelease(pos); }
    }

    private static string? AxText(nint element, nint attribute)
    {
        if (AXUIElementCopyAttributeValue(element, attribute, out var value) != 0 || value == 0) return null;
        try { return Text(value); } finally { CFRelease(value); }
    }

    private static bool? Bool(nint element, nint attribute)
    {
        if (AXUIElementCopyAttributeValue(element, attribute, out var value) != 0 || value == 0) return null;
        try
        {
            if (CFGetTypeID(value) == CFBooleanGetTypeID()) return CFBooleanGetValue(value);
            return CFNumberGetLong(value, SInt64, out var v) ? v != 0 : null;
        }
        finally { CFRelease(value); }
    }

    private static bool Same(CGRect a, CGRect b) =>
        Math.Abs(a.X - b.X) <= 2 && Math.Abs(a.Y - b.Y) <= 2 && Math.Abs(a.W - b.W) <= 2 && Math.Abs(a.H - b.H) <= 2;

    // ---------------------------------------------------------------- CoreFoundation helpers

    private static nint Cf(string text) => CFStringCreateWithCString(0, text, Utf8);

    private static long? Long(nint dict, nint key)
    {
        var n = CFDictionaryGetValue(dict, key);
        return n != 0 && CFNumberGetLong(n, SInt64, out var v) ? v : null;
    }

    private static double? Double(nint dict, nint key)
    {
        var n = CFDictionaryGetValue(dict, key);
        return n != 0 && CFNumberGetDouble(n, Float64, out var v) ? v : null;
    }

    private static string? Text(nint value)
    {
        if (value == 0 || CFGetTypeID(value) != CFStringGetTypeID()) return null;
        var buffer = new byte[1024];
        if (!CFStringGetCString(value, buffer, buffer.Length, Utf8)) return null;
        var length = Array.IndexOf(buffer, (byte)0);
        return Encoding.UTF8.GetString(buffer, 0, length < 0 ? buffer.Length : length);
    }

    // ---------------------------------------------------------------- browser tabs

    internal static readonly string[] TabBrowsers = ["Google Chrome", "Microsoft Edge", "Brave Browser"];

    /// <summary>
    /// Every tab of every window of the running Chromium browsers (Chrome, Edge, Brave), with the monitor each window is
    /// on; windows on desktops (Spaces) that are not showing are listed too, private (incognito) ones are not. A browser
    /// that is not running is left alone: asking AppleScript about it would start it. Read through osascript, only while
    /// a phone shows the Browser tabs widget.
    /// </summary>
    public BrowserTabs AllTabs()
    {
        var running = RunningBrowsers();
        if (running.Count == 0) return new(true, null, []);
        var displays = Displays();
        var output = _osa(ListTabsScript, [new JsonArray([.. running.Select(b => (JsonNode)JsonValue.Create(b))]).ToJsonString()], 8000);
        try
        {
            var root = JsonNode.Parse(output ?? "");
            if (root?["error"]?.GetValue<string>() is { } error) return new(false, Friendly(error), []);
            var windows = new List<BrowserWindow>();
            foreach (var w in root?["windows"]?.AsArray() ?? [])
            {
                var b = w!["bounds"]!;
                double D(string k) => b[k]!.GetValue<double>();
                var d = WindowMover.DisplayOf(displays, (int)D("x"), (int)D("y"), (int)D("w"), (int)D("h"));
                var tabs = (w["tabs"]?.AsArray() ?? []).Select(t => new BrowserTab(t!["id"]!.ToString(), t["title"]?.GetValue<string>() ?? "",
                    t["url"]?.GetValue<string>() ?? "", t["active"]?.GetValue<bool>() == true)).ToList();
                windows.Add(new(w["id"]!.ToString(), w["browser"]!.GetValue<string>(), d?.Id, d?.Name, w["minimized"]?.GetValue<bool>() == true, tabs));
            }
            // by monitor as they stand on the desk, then front to back within the browser
            var order = displays.Select(d => d.Id).ToList();
            return new(true, null, [.. windows.OrderBy(w => w.Display is null ? int.MaxValue : order.IndexOf(w.Display))]);
        }
        catch (Exception) { return new(false, "macOS did not answer", []); }
    }

    /// <summary>Shows a tab: it becomes its window's active tab, and the window and the browser come to the front.</summary>
    public string? ActivateTab(string browser, string window, string tab)
    {
        if (!TabBrowsers.Contains(browser)) return "Unknown browser";
        if (!RunningBrowsers().Contains(browser)) return $"{browser} is not running";
        var input = new JsonObject { ["browser"] = browser, ["window"] = window, ["tab"] = tab };
        var output = _osa(ActivateTabScript, [input.ToJsonString()], 6000);
        try { return JsonNode.Parse(output ?? "")?["error"]?.GetValue<string>() is { } e ? Friendly(e) : output is null ? "macOS did not answer" : null; }
        catch (Exception) { return "macOS did not answer"; }
    }

    public string? CloseTab(string browser, string window, string tab)
    {
        if (!TabBrowsers.Contains(browser)) return "Unknown browser";
        if (!RunningBrowsers().Contains(browser)) return $"{browser} is not running";
        var input = new JsonObject { ["browser"] = browser, ["window"] = window, ["tab"] = tab };
        var output = _osa(CloseTabScript, [input.ToJsonString()], 6000);
        try { return JsonNode.Parse(output ?? "")?["error"]?.GetValue<string>() is { } e ? Friendly(e) : output is null ? "macOS did not answer" : null; }
        catch (Exception) { return "macOS did not answer"; }
    }

    private static List<string> RunningBrowsers()
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var p in System.Diagnostics.Process.GetProcesses())
        {
            try { names.Add(p.ProcessName); } catch { /* gone */ }
            finally { p.Dispose(); }
        }
        return [.. TabBrowsers.Where(names.Contains)];
    }

    private static string Friendly(string error) =>
        error.Contains("-1743") || error.Contains("not allowed", StringComparison.OrdinalIgnoreCase)
            ? "Allow Nookpad to control the browser in System Settings › Privacy & Security › Automation" : error;

    private const string ListTabsScript = """
        function run(argv) {
          try {
            const out = [];
            for (const name of JSON.parse(argv[0])) {
              const app = Application(name);
              for (const w of app.windows()) {
                try {
                  if (w.mode && w.mode() === 'incognito') continue; // private windows stay private
                  const b = w.bounds(), ids = w.tabs.id(), titles = w.tabs.title(), urls = w.tabs.url(), active = w.activeTabIndex();
                  out.push({ id: String(w.id()), browser: name, minimized: w.minimized(), bounds: { x: b.x, y: b.y, w: b.width, h: b.height },
                    tabs: ids.map((id, i) => ({ id: String(id), title: titles[i] || '', url: urls[i] || '', active: i + 1 === active })) });
                } catch (e) {}
              }
            }
            return JSON.stringify({ windows: out });
          } catch (e) { return JSON.stringify({ error: String(e) }); }
        }
        """;

    private const string CloseTabScript = """
        function run(argv) {
          try {
            const input = JSON.parse(argv[0]);
            const app = Application(input.browser);
            const win = app.windows().find(w => { try { return String(w.id()) === String(input.window); } catch (e) { return false; } });
            if (!win) return JSON.stringify({ error: 'The window is gone' });
            const tab = win.tabs().find(t => { try { return String(t.id()) === String(input.tab); } catch (e) { return false; } });
            if (!tab) return JSON.stringify({ error: 'The tab is gone' });
            tab.close();
            return JSON.stringify({ ok: true });
          } catch (e) { return JSON.stringify({ error: String(e) }); }
        }
        """;

    private const string ActivateTabScript = """
        function run(argv) {
          try {
            const input = JSON.parse(argv[0]);
            const app = Application(input.browser);
            const win = app.windows().find(w => { try { return String(w.id()) === String(input.window); } catch (e) { return false; } });
            if (!win) return JSON.stringify({ error: 'The window is gone' });
            const i = win.tabs.id().map(String).indexOf(String(input.tab));
            if (i < 0) return JSON.stringify({ error: 'The tab is gone' });
            if (win.minimized()) win.minimized = false;
            win.activeTabIndex = i + 1;
            win.index = 1;
            app.activate();
            return JSON.stringify({ ok: true });
          } catch (e) { return JSON.stringify({ error: String(e) }); }
        }
        """;
}
