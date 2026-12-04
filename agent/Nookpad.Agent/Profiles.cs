using System.Text.Json;
using System.Text.RegularExpressions;

namespace Nookpad.Agent;

public sealed record ProfileItem(string Id, string Name);
public sealed record ProfileList(string Active, List<ProfileItem> Items);
sealed record ProfileFile(string Name, PanelLayout Layout);

/// <summary>
/// Several complete setups for one computer: each profile is a whole panel layout (pages, look, language and every widget
/// setting). panel.json stays the live one that phones read; the active profile's file is kept equal to it, and switching
/// loads another profile's file into it. Files live in a profiles folder beside panel.json.
/// </summary>
public sealed class ProfileStore
{
    public const int MaxProfilesCount = 12, MaxName = 30;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly string _dir;
    private readonly object _gate = new();

    public ProfileStore(string? dir = null) => _dir = Path.Combine(dir ?? AppPaths.ConfigDir, "profiles");

    private string FileOf(string id) => Path.Combine(_dir, id + ".json");
    private string ActiveFile => Path.Combine(_dir, "active.txt");
    private static readonly Regex Safe = new("^[a-z0-9-]{1,40}$", RegexOptions.Compiled);

    private ProfileFile? Read(string id)
    {
        if (!Safe.IsMatch(id) || !File.Exists(FileOf(id))) return null;
        try { return JsonSerializer.Deserialize<ProfileFile>(File.ReadAllText(FileOf(id)), Json); }
        catch (Exception e) when (e is IOException or JsonException) { return null; }
    }

    private void Write(string id, ProfileFile f)
    {
        Directory.CreateDirectory(_dir);
        var tmp = FileOf(id) + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(f, Json));
        File.Move(tmp, FileOf(id), overwrite: true);
    }

    private static string CleanName(string? name)
    {
        var n = (name ?? "").Trim(); if (n.Length > MaxName) n = n[..MaxName];
        return n;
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

    public string Active { get { lock (_gate) { try { var a = File.ReadAllText(ActiveFile).Trim(); return Safe.IsMatch(a) && File.Exists(FileOf(a)) ? a : ""; } catch (IOException) { return ""; } } } }

    private void SetActive(string id) { Directory.CreateDirectory(_dir); File.WriteAllText(ActiveFile, id); }

    /// <summary>The first time: the layout in use becomes the profile "Default".</summary>
    public void Ensure(PanelLayout current)
    {
        lock (_gate)
        {
            if (Active.Length > 0) return;
            var existing = List().Items.FirstOrDefault();
            if (existing is not null) { SetActive(existing.Id); return; }
            Write("default", new("Default", current)); SetActive("default");
        }
    }

    public ProfileList List()
    {
        lock (_gate)
        {
            var items = new List<ProfileItem>();
            if (Directory.Exists(_dir))
                foreach (var f in Directory.GetFiles(_dir, "*.json").OrderBy(f => f))
                {
                    var id = Path.GetFileNameWithoutExtension(f);
                    if (Read(id) is { } p) items.Add(new(id, p.Name));
                }
            return new(Active, items.OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).ToList());
        }
    }

    /// <summary>Keeps the active profile equal to the layout in use.</summary>
    public void Sync(PanelLayout current)
    {
        lock (_gate)
        {
            var a = Active; if (a.Length == 0) return;
            Write(a, new(Read(a)?.Name ?? a, current));
        }
    }

    /// <summary>A new profile that starts as a copy of the layout in use (or blank), and becomes the active one. Null when there are too many or no name.</summary>
    public string? Create(string? name, PanelLayout current, bool blank)
    {
        lock (_gate)
        {
            var n = CleanName(name);
            if (n.Length == 0 || List().Items.Count >= MaxProfilesCount) return null;
            Sync(current);
            var id = NewId(n);
            Write(id, new(n, blank ? PanelLayouts.Default() with { Language = current.Language } : current));
            SetActive(id);
            return id;
        }
    }

    /// <summary>A new profile with the given layout, which becomes the active one. Null when there are too many or no name.</summary>
    public string? CreateFrom(string? name, PanelLayout layout, PanelLayout current)
    {
        lock (_gate)
        {
            var n = CleanName(name);
            if (n.Length == 0 || List().Items.Count >= MaxProfilesCount) return null;
            Sync(current);
            var id = NewId(n);
            Write(id, new(n, layout)); SetActive(id);
            return id;
        }
    }

    /// <summary>Makes another profile the active one and returns its layout (null when there is no such profile).</summary>
    public PanelLayout? Use(string id, PanelLayout current)
    {
        lock (_gate)
        {
            if (Read(id) is not { } target) return null;
            Sync(current);
            SetActive(id);
            return PanelLayouts.Normalize(target.Layout);
        }
    }

    public bool Rename(string id, string? name)
    {
        lock (_gate)
        {
            var n = CleanName(name);
            if (n.Length == 0 || Read(id) is not { } p) return false;
            Write(id, p with { Name = n }); return true;
        }
    }

    /// <summary>Deletes a profile; the last one cannot go. When the active one goes, the next takes its place and its layout is returned.</summary>
    public (bool Ok, PanelLayout? Now) Delete(string id)
    {
        lock (_gate)
        {
            var list = List().Items;
            if (list.Count <= 1 || list.All(i => i.Id != id)) return (false, null);
            var wasActive = Active == id;
            File.Delete(FileOf(id));
            if (!wasActive) return (true, null);
            var next = List().Items[0].Id; SetActive(next);
            return (true, PanelLayouts.Normalize(Read(next)?.Layout));
        }
    }
}
