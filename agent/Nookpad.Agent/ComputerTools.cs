using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Nookpad.Agent;

public sealed record ProcInfo(int Pid, string Name, double Cpu, double MemMb, bool Protected);
public sealed record ProcList(bool Supported, List<ProcInfo> Items);
public sealed record VolumeInfo(bool Supported, int Level, bool Muted);
public sealed record BatteryInfo(string Name, int Percent, string Kind, bool? Charging);
public sealed record MicInfo(bool Supported, bool Muted, int Level);
public sealed record OnAirInfo(bool Supported, bool Mic, bool Camera);

/// <summary>
/// What the Processes, Volume, Batteries, On air and App console widgets read, and the few things they change.
/// macOS only for now; elsewhere every answer says it is not supported. Nothing here runs a command the phone typed:
/// a phone can only ask for a process to end, the volume to change, or a shortcut already saved on this computer.
/// </summary>
public sealed class ComputerTools
{
    private static readonly HashSet<string> Never = new(StringComparer.OrdinalIgnoreCase)
    {
        "kernel_task", "launchd", "WindowServer", "loginwindow", "Finder", "Dock", "SystemUIServer", "coreaudiod", "mds", "mds_stores",
        "ControlCenter", "NotificationCenter", "UserEventAgent", "cfprefsd", "distnoted", "NookpadAgent", "Nookpad.Agent", "dotnet", "sshd",
    };

    private readonly object _gate = new();
    private (DateTime At, List<BatteryInfo> Items)? _batteries;

    public static bool Supported => OperatingSystem.IsMacOS();

    // ------------------------------------------------------------ processes
    public ProcList Processes(int take = 12)
    {
        if (!Supported) return new(false, []);
        var me = Environment.UserName;
        var text = Sh.RunWithTimeout(4000, "ps", "-Aceo", "pid=,pcpu=,rss=,user=,comm=");
        if (text is null) return new(true, []);
        var list = new List<ProcInfo>();
        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var m = Regex.Match(line, @"^\s*(\d+)\s+([\d.,]+)\s+(\d+)\s+(\S+)\s+(.+?)\s*$");
            if (!m.Success || m.Groups[4].Value != me) continue;
            var pid = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            var cpu = double.Parse(m.Groups[2].Value.Replace(',', '.'), CultureInfo.InvariantCulture);
            var mb = long.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture) / 1024.0;
            var name = m.Groups[5].Value;
            list.Add(new(pid, name, Math.Round(cpu, 1), Math.Round(mb), IsProtected(pid, name)));
        }
        return new(true, list.OrderByDescending(p => p.Cpu).ThenByDescending(p => p.MemMb).Take(Math.Clamp(take, 1, 30)).ToList());
    }

    internal static bool IsProtected(int pid, string name) =>
        pid <= 1 || pid == Environment.ProcessId || Never.Contains(name);

    /// <summary>Asks one of this person's own processes to quit (SIGTERM), or ends it at once with <paramref name="force"/>. Null when sent, else the reason.</summary>
    public string? End(int pid, bool force)
    {
        if (!Supported) return "Not supported on this computer";
        var proc = Processes(30).Items.FirstOrDefault(p => p.Pid == pid) ?? AllOwn().FirstOrDefault(p => p.Pid == pid);
        if (proc is null) return "That process is gone";
        if (proc.Protected) return "That process is protected";
        return Sh.Run("kill", force ? "-KILL" : "-TERM", pid.ToString(CultureInfo.InvariantCulture)) is null ? "Could not end it" : null;
    }

    private static List<ProcInfo> AllOwn()
    {
        var text = Sh.RunWithTimeout(4000, "ps", "-Aceo", "pid=,pcpu=,rss=,user=,comm=");
        var me = Environment.UserName; var list = new List<ProcInfo>();
        foreach (var line in (text ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var m = Regex.Match(line, @"^\s*(\d+)\s+([\d.,]+)\s+(\d+)\s+(\S+)\s+(.+?)\s*$");
            if (!m.Success || m.Groups[4].Value != me) continue;
            var pid = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            list.Add(new(pid, m.Groups[5].Value, 0, 0, IsProtected(pid, m.Groups[5].Value)));
        }
        return list;
    }

    // ------------------------------------------------------------ volume
    public VolumeInfo Volume()
    {
        if (!Supported) return new(false, 0, false);
        var t = Sh.Run("osascript", "-e", "get volume settings");
        if (t is null) return new(true, 0, false);
        var level = Regex.Match(t, @"output volume:(\d+)");
        return new(true, level.Success ? int.Parse(level.Groups[1].Value, CultureInfo.InvariantCulture) : 0, t.Contains("output muted:true"));
    }

    public bool SetVolume(int? level, bool? muted)
    {
        if (!Supported) return false;
        var ok = true;
        if (level is { } l) ok &= Sh.Run("osascript", "-e", $"set volume output volume {Math.Clamp(l, 0, 100)}") is not null;
        if (muted is { } m) ok &= Sh.Run("osascript", "-e", $"set volume output muted {(m ? "true" : "false")}") is not null;
        return ok;
    }

    // ------------------------------------------------------------ batteries (this Mac and Bluetooth devices)
    public List<BatteryInfo> Batteries()
    {
        if (!Supported) return [];
        lock (_gate)
        {
            if (_batteries is { } c && DateTime.UtcNow - c.At < TimeSpan.FromSeconds(60)) return c.Items;
        }
        var items = new List<BatteryInfo>();
        var pm = Sh.Run("pmset", "-g", "batt");
        if (pm is not null && Regex.Match(pm, @"InternalBattery[^\n]*?(\d+)%;\s*([a-z ]+);") is { Success: true } b)
            items.Add(new(Environment.MachineName.Split('.')[0], int.Parse(b.Groups[1].Value, CultureInfo.InvariantCulture), "mac", b.Groups[2].Value.Trim() is "charging" or "finishing charge" or "charged" ? true : false));
        items.AddRange(ParseBluetooth(Sh.RunWithTimeout(8000, "system_profiler", "SPBluetoothDataType", "-json")));
        lock (_gate) _batteries = (DateTime.UtcNow, items);
        return items;
    }

    internal static List<BatteryInfo> ParseBluetooth(string? json)
    {
        var list = new List<BatteryInfo>();
        if (json is null) return list;
        try
        {
            using var doc = JsonDocument.Parse(json);
            foreach (var root in doc.RootElement.GetProperty("SPBluetoothDataType").EnumerateArray())
            {
                if (!root.TryGetProperty("device_connected", out var devs)) continue;
                foreach (var entry in devs.EnumerateArray())
                    foreach (var dev in entry.EnumerateObject())
                    {
                        var kind = dev.Value.TryGetProperty("device_minorType", out var k) ? k.GetString() ?? "" : "";
                        foreach (var key in new[] { "device_batteryLevelMain", "device_batteryLevelLeft", "device_batteryLevelRight", "device_batteryLevelCase" })
                        {
                            if (!dev.Value.TryGetProperty(key, out var v) || v.ValueKind != JsonValueKind.String) continue;
                            if (!int.TryParse(v.GetString()!.TrimEnd('%'), out var pct)) continue;
                            var part = key.EndsWith("Left") ? " L" : key.EndsWith("Right") ? " R" : key.EndsWith("Case") ? " case" : "";
                            list.Add(new(dev.Name + part, Math.Clamp(pct, 0, 100), kind.ToLowerInvariant(), null));
                        }
                    }
            }
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException) { }
        return list;
    }

    // ------------------------------------------------------------ on air: is a microphone or a camera in use
    public OnAirInfo OnAir()
    {
        if (!Supported) return new(false, false, false);
        try { return new(true, MicInUse(), CameraInUse()); }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or MarshalDirectiveException) { return new(false, false, false); }
    }

    [StructLayout(LayoutKind.Sequential)] private struct PropAddr { public uint Selector, Scope, Element; }
    private const string CoreAudio = "/System/Library/Frameworks/CoreAudio.framework/CoreAudio";
    private const string CoreMediaIO = "/System/Library/Frameworks/CoreMediaIO.framework/CoreMediaIO";
    [DllImport(CoreAudio)] private static extern int AudioObjectGetPropertyData(uint obj, ref PropAddr a, uint qualSize, nint qual, ref uint size, out uint data);
    [DllImport(CoreMediaIO)] private static extern int CMIOObjectGetPropertyDataSize(uint obj, ref PropAddr a, uint qualSize, nint qual, out uint size);
    [DllImport(CoreMediaIO)] private static extern int CMIOObjectGetPropertyData(uint obj, ref PropAddr a, uint qualSize, nint qual, uint size, out uint used, [Out] uint[] data);
    [DllImport(CoreMediaIO, EntryPoint = "CMIOObjectGetPropertyData")] private static extern int CMIOObjectGetUInt(uint obj, ref PropAddr a, uint qualSize, nint qual, uint size, out uint used, out uint data);

    private static uint Code(string s) => (uint)(s[0] << 24 | s[1] << 16 | s[2] << 8 | s[3]);

    private static bool MicInUse()
    {
        var a = new PropAddr { Selector = Code("dIn "), Scope = Code("glob"), Element = 0 };
        uint size = 4;
        if (AudioObjectGetPropertyData(1, ref a, 0, 0, ref size, out var dev) != 0 || dev == 0) return false;
        var r = new PropAddr { Selector = Code("gone"), Scope = Code("glob"), Element = 0 };
        size = 4;
        return AudioObjectGetPropertyData(dev, ref r, 0, 0, ref size, out var running) == 0 && running != 0;
    }

    private static bool CameraInUse()
    {
        var a = new PropAddr { Selector = Code("dev#"), Scope = Code("glob"), Element = 0 };
        if (CMIOObjectGetPropertyDataSize(1, ref a, 0, 0, out var size) != 0 || size == 0) return false;
        var ids = new uint[size / 4];
        if (CMIOObjectGetPropertyData(1, ref a, 0, 0, size, out _, ids) != 0) return false;
        foreach (var id in ids)
        {
            var r = new PropAddr { Selector = Code("gone"), Scope = Code("glob"), Element = 0 };
            if (CMIOObjectGetUInt(id, ref r, 0, 0, 4, out _, out var running) == 0 && running != 0) return true;
        }
        return false;
    }

    // ------------------------------------------------------------ the app in front
    public string? Frontmost()
    {
        if (!Supported) return null;
        var asn = Sh.Run("lsappinfo", "front")?.Trim();
        if (string.IsNullOrEmpty(asn)) return null;
        var info = Sh.Run("lsappinfo", "info", "-only", "name", asn);
        var m = info is null ? null : Regex.Match(info, "=\"(.+)\"");
        return m is { Success: true } ? m.Groups[1].Value : null;
    }

    // ------------------------------------------------------------ shortcuts saved on this computer
    /// <summary>Runs one saved shortcut. Only four kinds exist: open an app, open a web address, a media key, a volume step.</summary>
    public async Task<string?> Run(PanelShortcut s, IMediaSource media)
    {
        switch (s.Kind)
        {
            case "app": return Supported ? (Sh.Run("open", "-a", s.Value) is null ? "Could not open that app" : null) : "Not supported on this computer";
            case "url": return Supported && s.Value.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? (Sh.Run("open", s.Value) is null ? "Could not open it" : null) : "Not supported on this computer";
            case "media": return Media.Actions.Contains(s.Value) && await media.Command(s.Value) ? null : "Nothing is playing";
            case "volume":
                var v = Volume();
                return s.Value switch
                {
                    "up" => SetVolume(Math.Min(100, v.Level + 10), false) ? null : "Could not change the volume",
                    "down" => SetVolume(Math.Max(0, v.Level - 10), null) ? null : "Could not change the volume",
                    "micmute" => SetMic(!Mic().Muted) ? null : "Could not change the sound",
                    "mute" => SetVolume(null, !v.Muted) ? null : "Could not change the volume",
                    _ => "Unknown shortcut",
                };
            case "keys": return await Keys.Press(s.Value);
            case "system": return Supported ? (Sh.Run("pmset", "displaysleepnow") is null ? "Could not sleep the display" : null) : "Not supported on this computer";
            default: return "Unknown shortcut";
        }
    }

    // ------------------------------------------------------------ the deck: quick sound and screen switches
    // the microphone level to come back to when it is switched on again; kept in a file so a restart does not forget it
    private static readonly string MicFile = Path.Combine(AppPaths.ConfigDir, "mic-level.txt");
    private int _micLevel = LoadMicLevel();
    private static int LoadMicLevel() { try { return int.TryParse(File.ReadAllText(MicFile), out var n) && n is > 0 and <= 100 ? n : 75; } catch (IOException) { return 75; } }
    private void RememberMic(int level)
    {
        if (level <= 0 || level == _micLevel) return;
        _micLevel = level;
        try { Directory.CreateDirectory(AppPaths.ConfigDir); File.WriteAllText(MicFile, level.ToString(CultureInfo.InvariantCulture)); } catch (IOException) { }
    }

    private static int? ReadInput()
    {
        var t = Sh.Run("osascript", "-e", "input volume of (get volume settings)");
        return t is not null && int.TryParse(Regex.Match(t, @"\d+").Value, out var n) ? n : null;
    }

    /// <summary>The system microphone: muted means its input level is 0, so every app (Zoom, Meet, a browser…) hears silence.</summary>
    public MicInfo Mic()
    {
        if (!Supported) return new(false, false, 0);
        return ReadInput() is { } l ? new(true, l == 0, l) : new(true, false, 0);
    }

    public bool SetMic(bool muted)
    {
        if (!Supported) return false;
        if (ReadInput() is { } now) RememberMic(now);
        return Sh.Run("osascript", "-e", $"set volume input volume {(muted ? 0 : _micLevel)}") is not null;
    }

    /// <summary>emergency (speakers muted, microphone to 0), micsoff, micson, sleepdisplay. Null when done, else the reason.</summary>
    public string? Deck(string action)
    {
        if (!Supported) return "Not supported on this computer";
        int InputLevel() => ReadInput() ?? 0;
        switch (action)
        {
            case "emergency":
                RememberMic(InputLevel());
                var a = Sh.Run("osascript", "-e", "set volume output muted true -- emergency") is not null;
                return Sh.Run("osascript", "-e", "set volume input volume 0") is not null && a ? null : "Could not change the sound";
            case "micsoff":
                RememberMic(InputLevel());
                return Sh.Run("osascript", "-e", "set volume input volume 0") is not null ? null : "Could not change the sound";
            case "micson": return Sh.Run("osascript", "-e", $"set volume input volume {_micLevel}") is not null ? null : "Could not change the sound";
            case "sleepdisplay": return Sh.Run("pmset", "displaysleepnow") is not null ? null : "Could not sleep the display";
            default: return "Unknown action";
        }
    }
}
