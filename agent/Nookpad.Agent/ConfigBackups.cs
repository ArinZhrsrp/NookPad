using System.Globalization;

namespace Nookpad.Agent;

/// <summary>
/// Copies of the settings and the profiles, so nothing a user made is lost to a mistake (a reset, a stale page, a bad
/// update): <c>backups/&lt;yyyyMMdd-HHmmss&gt;/</c> next to config.json, holding config.json and page-profiles/*.json.
/// One is taken when the agent starts and before a save, at most every <see cref="Every"/>; the newest
/// <see cref="Keep"/> are kept. Owner-only, like config.json: they hold the same keys.
/// </summary>
public static class ConfigBackups
{
    public const int Keep = 40;
    public static readonly TimeSpan Every = TimeSpan.FromMinutes(10);
    private static readonly Lock Gate = new();

    public static string Dir(string configDir) => Path.Combine(configDir, "backups");

    /// <summary>Takes a copy unless the newest is younger than <see cref="Every"/> (<paramref name="force"/> skips that).
    /// Returns the folder it wrote, or null. Never throws: a failed copy must not stop a save.</summary>
    public static string? Snapshot(string configPath, DateTimeOffset now, bool force = false)
    {
        try
        {
            lock (Gate)
            {
                var configDir = Path.GetDirectoryName(Path.GetFullPath(configPath))!;
                if (!File.Exists(configPath)) return null;
                var root = Dir(configDir);
                var existing = List(configDir);
                if (!force && existing.Count > 0 && now - existing[0].At < Every) return null;
                var name = now.ToLocalTime().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
                var target = Path.Combine(root, name);
                for (var n = 2; Directory.Exists(target); n++) target = Path.Combine(root, $"{name}-{n}");
                Directory.CreateDirectory(Path.Combine(target, "page-profiles"));
                AppPaths.CopyPrivate(configPath, Path.Combine(target, "config.json"));
                var profiles = Path.Combine(configDir, "page-profiles");
                if (Directory.Exists(profiles))
                    foreach (var f in Directory.GetFiles(profiles).Where(f => f.EndsWith(".json", StringComparison.Ordinal) || f.EndsWith(".txt", StringComparison.Ordinal)))
                        AppPaths.CopyPrivate(f, Path.Combine(target, "page-profiles", Path.GetFileName(f)));
                foreach (var old in List(configDir).Skip(Keep)) Directory.Delete(old.Path, true);
                return target;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>The copies, newest first.</summary>
    public static List<(string Path, DateTimeOffset At)> List(string configDir)
    {
        var root = Dir(configDir);
        if (!Directory.Exists(root)) return [];
        var list = new List<(string, DateTimeOffset)>();
        foreach (var d in Directory.GetDirectories(root))
        {
            // the folder's name is its time (local, as the user reads it); a "-2" suffix is a second one in that second
            var name = Path.GetFileName(d);
            if (name.Length < 15 || !File.Exists(Path.Combine(d, "config.json"))) continue;
            if (DateTime.TryParseExact(name[..15], "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var at))
                list.Add((d, new DateTimeOffset(at)));
        }
        return list.OrderByDescending(x => x.Item2).ThenByDescending(x => x.Item1, StringComparer.Ordinal).ToList();
    }
}
