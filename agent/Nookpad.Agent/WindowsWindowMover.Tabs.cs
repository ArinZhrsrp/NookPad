#if WINDOWS
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Nookpad.Agent;

/// <summary>
/// Browser tabs on Windows (Chrome, Edge, Brave): Windows has no AppleScript, so the tabs are read from each browser
/// window's tab strip through UI Automation, the accessibility interface screen readers use. A tab is shown by selecting
/// it there and closed with its close button, as a click would. Only the shown tab's address can be read (from the
/// address bar); the others list their titles. Private windows (Incognito, InPrivate) are left out, as on macOS.
/// </summary>
internal sealed partial class WindowsWindowMover
{
    private static readonly Dictionary<string, string> TabBrowserProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        ["chrome"] = "Google Chrome", ["msedge"] = "Microsoft Edge", ["brave"] = "Brave Browser",
    };

    private const int UIA_ControlTypePropertyId = 30003, UIA_NamePropertyId = 30005, UIA_ValueValuePropertyId = 30045,
        UIA_SelectionItemIsSelectedPropertyId = 30079;
    private const int UIA_TabItemControlTypeId = 50019, UIA_ButtonControlTypeId = 50000, UIA_EditControlTypeId = 50004;
    private const int UIA_InvokePatternId = 10000, UIA_SelectionItemPatternId = 10010, UIA_LegacyIAccessiblePatternId = 10018;
    private const int TreeScope_Children = 2, TreeScope_Descendants = 4;

    public BrowserTabs AllTabs()
    {
        var browsers = BrowserWindows();
        if (browsers.Count == 0) return new(true, null, []);
        var monitors = Monitors();
        try
        {
            var uia = Automation();
            var windows = new List<BrowserWindow>();
            foreach (var (hwnd, browser) in browsers)
            {
                var tabs = TabElements(uia, hwnd);
                if (tabs.Count == 0) continue; // an installed web app or a pop-up: no tab strip
                string? activeUrl = null;
                var list = new List<BrowserTab>();
                for (var i = 0; i < tabs.Count; i++)
                {
                    var name = Text(tabs[i], UIA_NamePropertyId) ?? "";
                    var active = Flag(tabs[i], UIA_SelectionItemIsSelectedPropertyId);
                    if (active) activeUrl ??= AddressBar(uia, hwnd);
                    list.Add(new(TabId(i, name), name, active ? activeUrl ?? "" : "", active));
                }
                var handle = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
                var monitor = monitors.FirstOrDefault(m => m.Handle == handle) ?? monitors.FirstOrDefault();
                windows.Add(new(((long)hwnd).ToString(), browser, monitor?.Display.Id, monitor?.Display.Name, IsIconic(hwnd), list));
            }
            // by monitor as they stand on the desk, then front to back
            var order = monitors.Select(m => m.Display.Id).ToList();
            return new(true, null, [.. windows.OrderBy(w => w.Display is null ? int.MaxValue : order.IndexOf(w.Display))]);
        }
        catch (Exception) { return new(false, "Windows did not list the browser tabs", []); }
    }

    public string? ActivateTab(string browser, string window, string tab)
    {
        if (Find(browser, window, tab, out var hwnd, out var uia, out var element) is { } error) return error;
        if (IsIconic(hwnd)) ShowWindow(hwnd, SW_RESTORE);
        if (!Select(element!)) return "The browser did not switch to the tab";
        ToFront(hwnd);
        return null;
    }

    public string? CloseTab(string browser, string window, string tab)
    {
        if (Find(browser, window, tab, out var hwnd, out var uia, out var element) is { } error) return error;
        var button = FindFirst(uia!, element!, TreeScope_Children, UIA_ControlTypePropertyId, UIA_ButtonControlTypeId);
        if (button is not null && Press(button)) return null;
        // a narrow tab hides its close button: show it, then close it as Ctrl+W would
        if (IsIconic(hwnd)) ShowWindow(hwnd, SW_RESTORE);
        if (!Select(element!)) return "The browser did not close the tab";
        ToFront(hwnd);
        Thread.Sleep(150);
        return KeySender.SendCombo(["ctrl", "w"]) ? null : "The browser did not close the tab";
    }

    /// <summary>The tab a phone tapped: still at its place with the same title, or else the only tab with that title.</summary>
    private string? Find(string browser, string window, string tab, out nint hwnd, out IUIAutomation? uia, out IUIAutomationElement? element)
    {
        hwnd = 0; uia = null; element = null;
        if (!TabBrowserProcesses.ContainsValue(browser)) return "Unknown browser";
        if (!long.TryParse(window, out var id)) return "The window is gone";
        var handle = (nint)id;
        hwnd = handle;
        if (!BrowserWindows().Any(b => b.Hwnd == handle && b.Browser == browser)) return "The window is gone";
        var sep = tab.IndexOf('|');
        if (sep < 0 || !int.TryParse(tab[..sep], out var index)) return "The tab is gone";
        var title = tab[(sep + 1)..];
        try
        {
            uia = Automation();
            var tabs = TabElements(uia, hwnd);
            if (index < tabs.Count && TitleKey(Text(tabs[index], UIA_NamePropertyId) ?? "") == title) { element = tabs[index]; return null; }
            var same = tabs.Where(t => TitleKey(Text(t, UIA_NamePropertyId) ?? "") == title).ToList();
            if (same.Count == 1) { element = same[0]; return null; }
            return "The tab is gone";
        }
        catch (Exception) { return "Windows did not answer"; }
    }

    private static string TabId(int index, string name) => $"{index}|{TitleKey(name)}";
    // the id travels to the phone and back: a long title is cut, the same way both times
    private static string TitleKey(string name) => name.Length > 120 ? name[..120] : name;

    /// <summary>The browsers' own windows, front to back, without private ones.</summary>
    private static List<(nint Hwnd, string Browser)> BrowserWindows()
    {
        var list = new List<(nint, string)>();
        foreach (var hwnd in TopWindows())
        {
            var cls = new StringBuilder(64); GetClassName(hwnd, cls, cls.Capacity);
            if (cls.ToString() != "Chrome_WidgetWin_1") continue;
            GetWindowThreadProcessId(hwnd, out var pid);
            string name;
            try { using var p = Process.GetProcessById((int)pid); name = p.ProcessName; } catch { continue; }
            if (!TabBrowserProcesses.TryGetValue(name, out var browser)) continue;
            var title = Title(hwnd) ?? "";
            if (PrivateTitle(title)) continue; // private windows stay private
            list.Add((hwnd, browser));
        }
        return list;
    }

    /// <summary>Chrome ends a private window's title with "(Incognito)", Brave with "(Private)", Edge marks it "InPrivate".</summary>
    internal static bool PrivateTitle(string title) =>
        title.EndsWith("(Incognito)", StringComparison.OrdinalIgnoreCase) || title.EndsWith("(Private)", StringComparison.OrdinalIgnoreCase)
        || System.Text.RegularExpressions.Regex.IsMatch(title, @"\bInPrivate\b");

    private static List<IUIAutomationElement> TabElements(IUIAutomation uia, nint hwnd)
    {
        var root = uia.ElementFromHandle(hwnd);
        var condition = uia.CreatePropertyCondition(UIA_ControlTypePropertyId, UIA_TabItemControlTypeId);
        var found = root.FindAll(TreeScope_Descendants, condition);
        var list = new List<IUIAutomationElement>();
        if (found is null) return list;
        for (var i = 0; i < found.Length; i++) list.Add(found.GetElement(i));
        return list;
    }

    private static string? AddressBar(IUIAutomation uia, nint hwnd)
    {
        try
        {
            var edit = FindFirst(uia, uia.ElementFromHandle(hwnd), TreeScope_Descendants, UIA_ControlTypePropertyId, UIA_EditControlTypeId);
            return edit is null ? null : Text(edit, UIA_ValueValuePropertyId);
        }
        catch (Exception) { return null; }
    }

    private static IUIAutomationElement? FindFirst(IUIAutomation uia, IUIAutomationElement from, int scope, int property, object value)
    {
        try { return from.FindFirst(scope, uia.CreatePropertyCondition(property, value)); }
        catch (Exception) { return null; }
    }

    private static bool Select(IUIAutomationElement tab)
    {
        try
        {
            if (tab.GetCurrentPattern(UIA_SelectionItemPatternId) is IUIAutomationSelectionItemPattern s) { s.Select(); return true; }
        }
        catch (Exception) { /* try the next way */ }
        return Press(tab);
    }

    private static bool Press(IUIAutomationElement element)
    {
        try
        {
            if (element.GetCurrentPattern(UIA_InvokePatternId) is IUIAutomationInvokePattern invoke) { invoke.Invoke(); return true; }
        }
        catch (Exception) { /* try the next way */ }
        try
        {
            if (element.GetCurrentPattern(UIA_LegacyIAccessiblePatternId) is IUIAutomationLegacyIAccessiblePattern legacy) { legacy.DoDefaultAction(); return true; }
        }
        catch (Exception) { /* nothing else to try */ }
        return false;
    }

    private static string? Text(IUIAutomationElement element, int property)
    {
        try { return element.GetCurrentPropertyValue(property) as string; } catch (Exception) { return null; }
    }

    private static bool Flag(IUIAutomationElement element, int property)
    {
        try { return element.GetCurrentPropertyValue(property) is true; } catch (Exception) { return false; }
    }

    private static IUIAutomation Automation() =>
        (IUIAutomation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("ff48dba4-60ef-4201-aa87-54103eef594e"))!)!;

    // UI Automation's COM interfaces (UIAutomationClient.h), declared up to the last method used, in vtable order

    [ComImport, Guid("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IUIAutomation
    {
        void CompareElements();
        void CompareRuntimeIds();
        void GetRootElement();
        IUIAutomationElement ElementFromHandle(nint hwnd);
        void ElementFromPoint();
        void GetFocusedElement();
        void GetRootElementBuildCache();
        void ElementFromHandleBuildCache();
        void ElementFromPointBuildCache();
        void GetFocusedElementBuildCache();
        void CreateTreeWalker();
        void get_ControlViewWalker();
        void get_ContentViewWalker();
        void get_RawViewWalker();
        void get_RawViewCondition();
        void get_ControlViewCondition();
        void get_ContentViewCondition();
        void CreateCacheRequest();
        void CreateTrueCondition();
        void CreateFalseCondition();
        IUIAutomationCondition CreatePropertyCondition(int propertyId, [MarshalAs(UnmanagedType.Struct)] object value);
    }

    [ComImport, Guid("352ffba8-0973-437c-a61f-f64cafd81df9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IUIAutomationCondition { }

    [ComImport, Guid("d22108aa-8ac5-49a5-837b-37bbb3d7591e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IUIAutomationElement
    {
        void SetFocus();
        void GetRuntimeId();
        IUIAutomationElement? FindFirst(int scope, IUIAutomationCondition condition);
        IUIAutomationElementArray? FindAll(int scope, IUIAutomationCondition condition);
        void FindFirstBuildCache();
        void FindAllBuildCache();
        void BuildUpdatedCache();
        [return: MarshalAs(UnmanagedType.Struct)] object? GetCurrentPropertyValue(int propertyId);
        void GetCurrentPropertyValueEx();
        void GetCachedPropertyValue();
        void GetCachedPropertyValueEx();
        void GetCurrentPatternAs();
        void GetCachedPatternAs();
        [return: MarshalAs(UnmanagedType.IUnknown)] object? GetCurrentPattern(int patternId);
    }

    [ComImport, Guid("14314595-b4bc-4055-95f2-58f2e42c9855"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IUIAutomationElementArray
    {
        int Length { get; }
        IUIAutomationElement GetElement(int index);
    }

    [ComImport, Guid("fb377fbe-8ea6-46d5-9c73-6499642d3059"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IUIAutomationInvokePattern
    {
        void Invoke();
    }

    [ComImport, Guid("a8efa66a-0fda-421a-9194-38021f3578ea"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IUIAutomationSelectionItemPattern
    {
        void Select();
    }

    [ComImport, Guid("828055ad-355b-4435-86d5-3b51c14a9b1b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IUIAutomationLegacyIAccessiblePattern
    {
        void Select(int flagsSelect);
        void DoDefaultAction();
    }
}
#endif
