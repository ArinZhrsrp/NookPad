using System.Diagnostics;
using System.Text;

namespace Nookpad.Agent;

/// <summary>
/// What a phone can ask of this computer through the Phone bridge: put text on the clipboard, show a notification. Both are off
/// until chosen in the dashboard, both macOS only for now, and nothing is stored or logged.
/// </summary>
public static class Bridge
{
    public const int MaxClipboard = 100_000;

    public static bool SetClipboard(string text)
    {
        if (!OperatingSystem.IsMacOS()) return false;
        try
        {
            var psi = new ProcessStartInfo("pbcopy") { RedirectStandardInput = true, UseShellExecute = false, CreateNoWindow = true };
            psi.Environment["LC_CTYPE"] = "UTF-8";
            using var p = Process.Start(psi);
            if (p is null) return false;
            p.StandardInput.Write(text); p.StandardInput.Close();
            return p.WaitForExit(3000) && p.ExitCode == 0;
        }
        catch { return false; }
    }

    /// <summary>A notification on this computer. The words travel as arguments, never as script text.</summary>
    public static bool ShowNotification(string app, string title, string text)
    {
        if (!OperatingSystem.IsMacOS()) return false;
        static string Cut(string v, int max) { v = (v ?? "").Replace('\0', ' ').Trim(); return v.Length > max ? v[..max] : v; }
        var head = string.IsNullOrWhiteSpace(app) ? "Phone" : "Phone · " + Cut(app, 40);
        return Sh.RunWithTimeout(4000, "osascript", "-e", "on run argv", "-e", "display notification (item 3 of argv) with title (item 1 of argv) subtitle (item 2 of argv)", "-e", "end run",
            head, Cut(title, 100), Cut(text, 300).Length == 0 ? " " : Cut(text, 300)) is not null;
    }
}
