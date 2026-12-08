using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Nookpad.Agent;

/// <summary>
/// macOS: the Accessibility permission that moving windows, the trackpad and sending keys need. No app can switch it on
/// itself, so the agent asks macOS once at start (its own dialog, with Open System Settings, and Nookpad is added to the
/// list), and opens the Accessibility list itself when the phone asks for something the permission is missing for.
/// </summary>
internal static class MacAccessibility
{
    private const string AppServices = "/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices";
    private const string ObjC = "/usr/lib/libobjc.A.dylib";
    [DllImport(AppServices)] private static extern byte AXIsProcessTrusted();
    [DllImport(AppServices)] private static extern byte AXIsProcessTrustedWithOptions(IntPtr options);
    [DllImport(ObjC)] private static extern IntPtr objc_getClass(string name);
    [DllImport(ObjC)] private static extern IntPtr sel_registerName(string name);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr self, IntPtr sel, IntPtr a);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr self, IntPtr sel, IntPtr a, IntPtr b);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr SendBool(IntPtr self, IntPtr sel, sbyte a);

    internal const string SettingsUrl = "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility";

    /// <summary>Off in the tests, which must never put a dialog or System Settings on the screen.</summary>
    internal static bool Enabled = !AppDomain.CurrentDomain.FriendlyName.StartsWith("testhost", StringComparison.OrdinalIgnoreCase);

    private static long _lastOpened;

    public static bool Trusted() => OperatingSystem.IsMacOS() && AXIsProcessTrusted() != 0;

    /// <summary>At start, without the permission: macOS's own dialog, which also puts Nookpad in the Accessibility list.</summary>
    public static void AskAtStart(ILogger log)
    {
        if (!Enabled || !OperatingSystem.IsMacOS() || Trusted()) return;
        try
        {
            var utf8 = Marshal.StringToCoTaskMemUTF8("AXTrustedCheckOptionPrompt");
            IntPtr key;
            try { key = Send(objc_getClass("NSString"), sel_registerName("stringWithUTF8String:"), utf8); }
            finally { Marshal.FreeCoTaskMem(utf8); }
            var yes = SendBool(objc_getClass("NSNumber"), sel_registerName("numberWithBool:"), 1);
            var options = Send(objc_getClass("NSDictionary"), sel_registerName("dictionaryWithObject:forKey:"), yes, key);
            AXIsProcessTrustedWithOptions(options);
            log.LogInformation("Accessibility is not allowed yet: macOS was asked to show its dialog");
        }
        catch (Exception e) { log.LogWarning(e, "Could not ask macOS for Accessibility"); }
    }

    /// <summary>
    /// The phone asked for something that needs the permission: open System Settings at the Accessibility list on the
    /// Mac, at most once every 30 seconds so a dragged trackpad does not keep bringing it to the front.
    /// </summary>
    public static void OpenSettings()
    {
        if (!Enabled || !OperatingSystem.IsMacOS()) return;
        var now = Environment.TickCount64;
        var last = Interlocked.Read(ref _lastOpened);
        if (last != 0 && now - last < 30_000) return;
        if (Interlocked.CompareExchange(ref _lastOpened, now, last) != last) return;
        try { Process.Start(new ProcessStartInfo("open", SettingsUrl) { UseShellExecute = false })?.Dispose(); }
        catch { /* the hint the phone shows still says where to go */ }
    }
}
