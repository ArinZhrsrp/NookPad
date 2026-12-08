using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Nookpad.Agent;

public sealed record ProfileItem(string Id, string Name);
public sealed record ProfileList(string Active, List<ProfileItem> Items);

/// <summary>
/// Several setups for one computer ("Work", "Game", ...). A profile holds the panel's pages, its shortcuts and its look:
/// the display settings in <see cref="LookKeys"/> and the wallpaper picture. Everything else (rules, keys, accounts) is
/// shared by all profiles; a profile saved before shortcuts were part of one keeps the shortcuts in use when switched to. config.json stays the live setup that phones read; switching first saves the live pages and
/// look into the profile in use, then puts the other profile's into config.json. Files live in a page-profiles folder beside
/// config.json: &lt;id&gt;.json, &lt;id&gt;.wallpaper.&lt;ext&gt; and active.txt.
/// </summary>
public sealed class ProfileStore(ConfigStore config, string configDir)
{
    public const int MaxProfiles = 12, MaxName = 30;

    /// <summary>The display settings that belong to a profile; the rest of "display" (language, PIN, standby, sounds...) is shared.</summary>
    public static readonly string[] LookKeys = ["appearance", "wallpaper", "theme", "accent", "artTint", "pageBar", "pageBarSide", "controlsTop", "homeScreen", "orientation", "tabletRows"];

    private static readonly string[] WallpaperExts = [".jpg", ".png", ".webp"];
    private static readonly Regex Safe = new("^[a-z0-9-]{1,40}$", RegexOptions.Compiled);
    // not "profiles": the main branch keeps its own profiles (whole panel layouts, another format) there
    private readonly string _dir = Path.Combine(configDir, "page-profiles");
    private readonly Lock _gate = new();

    private string FileOf(string id) => Path.Combine(_dir, id + ".json");
    private string ActiveFile => Path.Combine(_dir, "active.txt");

    private JsonObject? Read(string id)
    {
        if (!Safe.IsMatch(id) || !File.Exists(FileOf(id))) return null;
        try { return JsonNode.Parse(File.ReadAllText(FileOf(id))) is JsonObject { } p && p["pages"] is JsonArray ? p : null; }
        catch (Exception e) when (e is IOException or JsonException) { return null; }
    }

    private void Write(string id, JsonObject p)
    {
        Directory.CreateDirectory(_dir);
        var tmp = FileOf(id) + ".tmp";
        AppPaths.WriteAllTextPrivate(tmp, p.ToJsonString(ConfigStore.WriteOpts));
        File.Move(tmp, FileOf(id), overwrite: true);
    }

    private static string NameOf(JsonObject p, string id) => p["name"]?.GetValue<string>() is { Length: > 0 } n ? n : id;

    private static string CleanName(string? name)
    {
        var n = (name ?? "").Trim();
        return n.Length > MaxName ? n[..MaxName].Trim() : n;
    }

    private string NewId(string name)
    {
        var slug = Regex.Replace(name.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
        if (slug.Length == 0) slug = "profile";
        if (slug.Length > 30) slug = slug[..30].TrimEnd('-');
        var id = slug; var n = 2;
        while (File.Exists(FileOf(id))) id = slug + "-" + n++;
        return id;
    }

    private string ActiveId
    {
        get { try { var a = File.ReadAllText(ActiveFile).Trim(); return Safe.IsMatch(a) && File.Exists(FileOf(a)) ? a : ""; } catch (IOException) { return ""; } }
    }

    private void SetActive(string id) { Directory.CreateDirectory(_dir); File.WriteAllText(ActiveFile, id); }

    /// <summary>The live pages and look, as a profile named <paramref name="name"/>.</summary>
    private JsonObject Snapshot(string name)
    {
        var live = JsonSerializer.SerializeToNode(config.Get(), ConfigStore.WriteOpts)!.AsObject();
        var look = new JsonObject();
        if (live["display"] is JsonObject display)
            foreach (var k in LookKeys)
                if (display[k] is { } v) look[k] = v.DeepClone();
        return new JsonObject
        {
            ["name"] = name, ["pages"] = live["pages"]?.DeepClone() ?? new JsonArray(),
            ["shortcuts"] = live["shortcuts"]?.DeepClone() ?? new JsonArray(), ["look"] = look,
        };
    }

    // the wallpaper picture: config folder <-> profiles folder
    private string? LiveWallpaper() => WallpaperExts.Select(e => Path.Combine(configDir, "wallpaper" + e)).FirstOrDefault(File.Exists);
    private void StoreWallpaper(string id)
    {
        foreach (var e in WallpaperExts) File.Delete(Path.Combine(_dir, id + ".wallpaper" + e));
        if (LiveWallpaper() is { } live) AppPaths.CopyPrivate(live, Path.Combine(_dir, id + ".wallpaper" + Path.GetExtension(live)));
    }
    private void LoadWallpaper(string id)
    {
        var stored = WallpaperExts.Select(e => Path.Combine(_dir, id + ".wallpaper" + e)).FirstOrDefault(File.Exists);
        var live = LiveWallpaper();
        if (stored is null) { if (live is not null) File.Delete(live); return; }
        var target = Path.Combine(configDir, "wallpaper" + Path.GetExtension(stored));
        AppPaths.CopyPrivate(stored, target + ".tmp");
        File.Move(target + ".tmp", target, overwrite: true);
        foreach (var e in WallpaperExts) { var other = Path.Combine(configDir, "wallpaper" + e); if (other != target) File.Delete(other); }
    }

    /// <summary>The first time: the setup in use becomes the profile "Default".</summary>
    private void Ensure()
    {
        if (ActiveId.Length > 0) return;
        if (Items().FirstOrDefault() is { } first) { SetActive(first.Id); return; }
        Write("default", Snapshot("Default")); StoreWallpaper("default"); SetActive("default");
    }

    private List<ProfileItem> Items()
    {
        var items = new List<ProfileItem>();
        if (Directory.Exists(_dir))
            foreach (var f in Directory.GetFiles(_dir, "*.json"))
            {
                var id = Path.GetFileNameWithoutExtension(f);
                if (Read(id) is { } p) items.Add(new(id, NameOf(p, id)));
            }
        return items.OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public ProfileList List() { lock (_gate) { Ensure(); return new(ActiveId, Items()); } }

    /// <summary>Saves the live pages and look into the profile in use.</summary>
    private void Sync()
    {
        var a = ActiveId; if (a.Length == 0) return;
        Write(a, Snapshot(NameOf(Read(a) ?? new JsonObject(), a))); StoreWallpaper(a);
    }

    /// <summary>Puts a profile's pages and look into config.json. Returns an error, or null.</summary>
    private string? Apply(JsonObject p)
    {
        var live = JsonSerializer.SerializeToNode(config.Get(), ConfigStore.WriteOpts)!.AsObject();
        live["pages"] = p["pages"]?.DeepClone() ?? new JsonArray();
        if (p["shortcuts"] is JsonArray shortcuts) live["shortcuts"] = shortcuts.DeepClone();
        var display = live["display"] as JsonObject ?? new JsonObject();
        foreach (var k in LookKeys) display.Remove(k);
        if (p["look"] is JsonObject look) foreach (var (k, v) in look) if (LookKeys.Contains(k)) display[k] = v?.DeepClone();
        live["display"] = display;
        return config.Save(live.ToJsonString(ConfigStore.WriteOpts));
    }

    /// <summary>Switches to another profile. Returns an error, or null.</summary>
    public string? Use(string id)
    {
        lock (_gate)
        {
            Ensure();
            if (Read(id) is not { } target) return "No such profile";
            if (id == ActiveId) return null;
            var was = ActiveId;
            Sync();
            // the picture first: a phone that hears of the new settings must find the new picture already there
            LoadWallpaper(id);
            if (Apply(target) is { } err) { LoadWallpaper(was); return err; }
            SetActive(id);
            return null;
        }
    }

    /// <summary>A new profile, which becomes the one in use: a copy of the current setup, or (blank) the starting pages and shortcuts with the current look.</summary>
    public string? Create(string? name, bool blank)
    {
        lock (_gate)
        {
            Ensure();
            var n = CleanName(name);
            if (n.Length == 0) return "Give it a name";
            if (Items().Count >= MaxProfiles) return $"At most {MaxProfiles} profiles";
            Sync();
            var id = NewId(n);
            var p = Snapshot(n);
            if (blank)
            {
                p["pages"] = new JsonArray(); // an empty page list gets the starting pages (ConfigStore.DefaultPages)
                p["shortcuts"] = AppPaths.DefaultShortcuts();
                if (Apply(p) is { } err) return err;
            }
            Write(id, blank ? Snapshot(n) : p); StoreWallpaper(id); SetActive(id);
            return null;
        }
    }

    /// <summary>A copy of a profile (pages, look and wallpaper) named "&lt;name&gt; copy", which becomes the one in use.</summary>
    public string? Duplicate(string id)
    {
        lock (_gate)
        {
            Ensure();
            if (Items().Count >= MaxProfiles) return $"At most {MaxProfiles} profiles";
            if (id == ActiveId) Sync(); // the live setup is newer than its file
            if (Read(id) is not { } source) return "No such profile";
            var name = CleanName(NameOf(source, id) + " copy");
            var copy = (JsonObject)source.DeepClone(); copy["name"] = name;
            var newId = NewId(name);
            Write(newId, copy);
            foreach (var e in WallpaperExts)
            {
                var pic = Path.Combine(_dir, id + ".wallpaper" + e);
                if (File.Exists(pic)) AppPaths.CopyPrivate(pic, Path.Combine(_dir, newId + ".wallpaper" + e));
            }
            if (id == ActiveId) { SetActive(newId); return null; } // the same setup: nothing on the panel changes
            Sync();
            LoadWallpaper(newId);
            if (Apply(copy) is { } err) { LoadWallpaper(ActiveId); return err; }
            SetActive(newId);
            return null;
        }
    }

    /// <summary>
    /// One part of the profile in use back to how it starts: "pages" (the starting pages) or "shortcuts" (the system's
    /// starting shortcuts). The rest of the profile (the other part, the look, the wallpaper) stays as it is.
    /// </summary>
    public string? Reset(string? part)
    {
        lock (_gate)
        {
            Ensure();
            if (part is not ("pages" or "shortcuts")) return "Nothing to reset";
            var live = JsonSerializer.SerializeToNode(config.Get(), ConfigStore.WriteOpts)!.AsObject();
            // what is replaced is kept first, next to the profile (not .json, so it is never listed as a profile):
            // a reset pressed by mistake can be undone by hand
            if (BackupFile(ActiveId, part) is { } backup)
            {
                Directory.CreateDirectory(_dir);
                AppPaths.WriteAllTextPrivate(backup + ".tmp", (live[part]?.DeepClone() ?? new JsonArray()).ToJsonString(ConfigStore.WriteOpts));
                File.Move(backup + ".tmp", backup, overwrite: true);
            }
            // an empty page list gets the starting pages (ConfigStore.DefaultPages)
            live[part] = part == "pages" ? new JsonArray() : AppPaths.DefaultShortcuts();
            if (config.Save(live.ToJsonString(ConfigStore.WriteOpts)) is { } err) return err;
            Sync();
            return null;
        }
    }

    /// <summary>Where <see cref="Reset"/> keeps the pages or shortcuts it replaced: page-profiles/&lt;id&gt;.&lt;part&gt;-before-reset.bak.</summary>
    public string? BackupFile(string id, string part) => Safe.IsMatch(id) ? Path.Combine(_dir, $"{id}.{part}-before-reset.bak") : null;

    /// <summary>The id of the profile in use, or "" before the first one exists.</summary>
    public string Active { get { lock (_gate) return ActiveId; } }

    public string? Rename(string id, string? name)
    {
        lock (_gate)
        {
            var n = CleanName(name);
            if (n.Length == 0) return "Give it a name";
            if (Read(id) is not { } p) return "No such profile";
            p["name"] = n; Write(id, p); return null;
        }
    }

    /// <summary>Deletes a profile. Deleting the one in use switches to another first; the last one cannot be deleted.</summary>
    public string? Delete(string id)
    {
        lock (_gate)
        {
            Ensure();
            if (Read(id) is null) return "No such profile";
            var others = Items().Where(i => i.Id != id).ToList();
            if (others.Count == 0) return "The last profile cannot be deleted";
            if (id == ActiveId)
            {
                if (Read(others[0].Id) is not { } next) return "Could not switch to another profile";
                LoadWallpaper(others[0].Id);
                if (Apply(next) is not null) { LoadWallpaper(id); return "Could not switch to another profile"; }
                SetActive(others[0].Id);
            }
            File.Delete(FileOf(id));
            foreach (var e in WallpaperExts) File.Delete(Path.Combine(_dir, id + ".wallpaper" + e));
            return null;
        }
    }
}
