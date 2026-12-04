using System.Runtime.InteropServices;

namespace Nookpad.Agent;

/// <summary>
/// Key presses for a shortcut: "cmd+shift+4", or steps separated by commas with "wait:300" pauses ("cmd+c, wait:200, cmd+v").
/// Sent as keyboard events only (the mouse is never touched); macOS needs the same Accessibility permission as moving windows.
/// </summary>
public static class Keys
{
    public sealed record Step(ushort Code, ulong Flags, int WaitMs);

    private static readonly Dictionary<string, ushort> Codes = BuildCodes();
    private static readonly Dictionary<string, ulong> Mods = new()
    { ["cmd"] = 0x100000, ["command"] = 0x100000, ["shift"] = 0x20000, ["alt"] = 0x80000, ["option"] = 0x80000, ["ctrl"] = 0x40000, ["control"] = 0x40000 };

    private static Dictionary<string, ushort> BuildCodes()
    {
        var d = new Dictionary<string, ushort>();
        const string letters = "a s d f h g z x c v _ b q w e r y t 1 2 3 4 6 5 = 9 7 - 8 0 ] o u [ i p _ l j ' k ; \\ , / n m .";
        var i = 0;
        foreach (var k in letters.Split(' ')) { if (k != "_") d[k] = (ushort)i; i++; }
        d["return"] = 36; d["enter"] = 36; d["tab"] = 48; d["space"] = 49; d["delete"] = 51; d["backspace"] = 51; d["escape"] = 53; d["esc"] = 53;
        d["left"] = 123; d["right"] = 124; d["down"] = 125; d["up"] = 126;
        d["f1"] = 122; d["f2"] = 120; d["f3"] = 99; d["f4"] = 118; d["f5"] = 96; d["f6"] = 97; d["f7"] = 98; d["f8"] = 100;
        d["f9"] = 101; d["f10"] = 109; d["f11"] = 103; d["f12"] = 111;
        return d;
    }

    /// <summary>The steps, or null when anything in it is unknown (at most 20 steps).</summary>
    public static List<Step>? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var steps = new List<Step>();
        foreach (var raw in text.Split(','))
        {
            var part = raw.Trim().ToLowerInvariant();
            if (part.StartsWith("wait:"))
            {
                if (!int.TryParse(part[5..], out var ms) || ms < 0 || ms > 5000) return null;
                steps.Add(new(0, 0, ms)); continue;
            }
            ulong flags = 0; ushort? code = null;
            foreach (var tok in part.Split('+', StringSplitOptions.TrimEntries))
            {
                if (Mods.TryGetValue(tok, out var f)) flags |= f;
                else if (code is null && Codes.TryGetValue(tok, out var c)) code = c;
                else return null;
            }
            if (code is null) return null;
            steps.Add(new(code.Value, flags, 0));
        }
        return steps.Count is > 0 and <= 20 ? steps : null;
    }

    private const string CG = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    [DllImport(CG)] private static extern nint CGEventCreateKeyboardEvent(nint source, ushort key, [MarshalAs(UnmanagedType.I1)] bool down);
    [DllImport(CG)] private static extern void CGEventSetFlags(nint ev, ulong flags);
    [DllImport(CG)] private static extern void CGEventPost(uint tap, nint ev);
    [DllImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")] private static extern void CFRelease(nint o);

    [DllImport(CG)] private static extern void CGEventKeyboardSetUnicodeString(nint ev, nint length, [MarshalAs(UnmanagedType.LPWStr)] string chars);

    /// <summary>Types text into the app in front, in pieces (any layout, any language). Keyboard events only; at most 500 characters.</summary>
    public static async Task<string?> Type(string text)
    {
        if (!OperatingSystem.IsMacOS()) return "Not supported on this computer";
        if (text.Length > 500) text = text[..500];
        for (var i = 0; i < text.Length;)
        {
            var n = Math.Min(char.IsHighSurrogate(text[Math.Min(i + 19, text.Length - 1)]) ? 19 : 20, text.Length - i);
            var piece = text.Substring(i, n); i += n;
            foreach (var down in new[] { true, false })
            {
                var ev = CGEventCreateKeyboardEvent(0, 0, down);
                if (ev == 0) return "Could not type";
                CGEventKeyboardSetUnicodeString(ev, piece.Length, piece); CGEventPost(0, ev); CFRelease(ev);
            }
            await Task.Delay(8);
        }
        return null;
    }

    public static async Task<string?> Press(string text)
    {
        if (!OperatingSystem.IsMacOS()) return "Not supported on this computer";
        var steps = Parse(text);
        if (steps is null) return "Unknown shortcut";
        foreach (var s in steps)
        {
            if (s.WaitMs > 0) { await Task.Delay(s.WaitMs); continue; }
            foreach (var down in new[] { true, false })
            {
                var ev = CGEventCreateKeyboardEvent(0, s.Code, down);
                if (ev == 0) return "Could not press the keys";
                CGEventSetFlags(ev, s.Flags); CGEventPost(0, ev); CFRelease(ev);
            }
            await Task.Delay(30);
        }
        return null;
    }
}
