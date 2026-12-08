using System.Text.Json.Nodes;
using Nookpad.Agent;
using Xunit;

/// <summary>
/// Profiles: each holds the pages, the look (display settings in ProfileStore.LookKeys) and the wallpaper picture;
/// switching saves the live ones into the profile in use and puts the other profile's into config.json.
/// </summary>
public sealed class ProfileTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("nookpad-profiles-").FullName;
    private string ConfigPath => Path.Combine(_dir, "config.json");
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    private ConfigStore Store(string pageTitle, string accent, string language = "en")
    {
        File.WriteAllText(ConfigPath, new JsonObject
        {
            ["pages"] = new JsonArray(new JsonObject { ["id"] = "p1", ["title"] = pageTitle, ["widgets"] = new JsonArray() }),
            ["display"] = new JsonObject { ["accent"] = accent, ["language"] = language },
        }.ToJsonString());
        return new ConfigStore(ConfigPath);
    }

    [Fact]
    public void The_setup_in_use_becomes_the_profile_Default()
    {
        var p = new ProfileStore(Store("Work", "#111111"), _dir).List();
        Assert.Equal("default", p.Active);
        Assert.Equal("Default", Assert.Single(p.Items).Name);
    }

    [Fact]
    public void Switching_swaps_pages_look_and_wallpaper_but_keeps_shared_settings()
    {
        var cfg = Store("Work", "#111111");
        var profiles = new ProfileStore(cfg, _dir);
        File.WriteAllBytes(Path.Combine(_dir, "wallpaper.jpg"), [1, 2, 3]);
        profiles.List();

        // a copy of Default named Game, then changed: other pages, another accent, a PNG wallpaper, another language
        Assert.Null(profiles.Create("Game", blank: false));
        Assert.Equal("game", profiles.List().Active);
        var live = JsonNode.Parse(File.ReadAllText(ConfigPath))!.AsObject();
        live["pages"]![0]!["title"] = "Steam";
        live["display"]!["accent"] = "#ff0000";
        live["display"]!["language"] = "de";
        Assert.Null(cfg.Save(live.ToJsonString()));
        File.Delete(Path.Combine(_dir, "wallpaper.jpg"));
        File.WriteAllBytes(Path.Combine(_dir, "wallpaper.png"), [9]);

        Assert.Null(profiles.Use("default"));
        Assert.Equal("Work", cfg.Get().Pages[0].Title);
        Assert.Equal("#111111", cfg.Get().Display.Accent);
        Assert.Equal("de", cfg.Get().Display.Language); // shared, not part of a profile
        Assert.Equal([1, 2, 3], File.ReadAllBytes(Path.Combine(_dir, "wallpaper.jpg")));
        Assert.False(File.Exists(Path.Combine(_dir, "wallpaper.png")));

        Assert.Null(profiles.Use("game"));
        Assert.Equal("Steam", cfg.Get().Pages[0].Title);
        Assert.Equal("#ff0000", cfg.Get().Display.Accent);
        Assert.Equal([9], File.ReadAllBytes(Path.Combine(_dir, "wallpaper.png")));
        Assert.False(File.Exists(Path.Combine(_dir, "wallpaper.jpg")));
    }

    [Fact]
    public void Deleting_the_profile_in_use_switches_to_another_and_the_last_one_stays()
    {
        var cfg = Store("Work", "#111111");
        var profiles = new ProfileStore(cfg, _dir);
        Assert.Null(profiles.Create("Nitro", blank: true));
        Assert.NotEqual("Work", cfg.Get().Pages[0].Title); // blank: the starting pages

        Assert.Null(profiles.Delete("nitro"));
        Assert.Equal("default", profiles.List().Active);
        Assert.Equal("Work", cfg.Get().Pages[0].Title);
        Assert.NotNull(profiles.Delete("default"));
        Assert.NotNull(profiles.Use("../config"));
        Assert.Null(profiles.Rename("default", "Kerja"));
        Assert.Equal("Kerja", Assert.Single(profiles.List().Items).Name);
    }

    [Fact]
    public void Duplicate_copies_the_live_setup_and_wallpaper_and_switches_to_the_copy()
    {
        var cfg = Store("Work", "#111111");
        var profiles = new ProfileStore(cfg, _dir);
        File.WriteAllBytes(Path.Combine(_dir, "wallpaper.jpg"), [7]);
        Assert.Null(profiles.Duplicate("default"));
        var list = profiles.List();
        Assert.Equal("default-copy", list.Active);
        Assert.Contains(list.Items, i => i.Name == "Default copy");
        Assert.Equal("Work", cfg.Get().Pages[0].Title);
        Assert.Equal([7], File.ReadAllBytes(Path.Combine(_dir, "page-profiles", "default-copy.wallpaper.jpg")));
    }

    [Fact]
    public void Reset_pages_changes_only_the_pages_and_reset_shortcuts_only_the_shortcuts()
    {
        var cfg = Store("Work", "#111111", "de");
        var profiles = new ProfileStore(cfg, _dir);
        var live = JsonNode.Parse(File.ReadAllText(ConfigPath))!.AsObject();
        live["shortcuts"] = new JsonArray(new JsonObject { ["id"] = "slack", ["label"] = "Slack", ["cmd"] = "open" });
        Assert.Null(cfg.Save(live.ToJsonString()));
        File.WriteAllBytes(Path.Combine(_dir, "wallpaper.jpg"), [7]);

        Assert.Null(profiles.Reset("pages"));
        Assert.NotEqual("Work", cfg.Get().Pages[0].Title);
        Assert.Equal("slack", Assert.Single(cfg.Get().Shortcuts).Id);
        Assert.Equal("#111111", cfg.Get().Display.Accent);
        Assert.Equal([7], File.ReadAllBytes(Path.Combine(_dir, "wallpaper.jpg")));

        var pagesNow = cfg.Get().Pages[0].Title;
        Assert.Null(profiles.Reset("shortcuts"));
        Assert.Contains(cfg.Get().Shortcuts, s => s.Id == "lock");
        Assert.Equal(pagesNow, cfg.Get().Pages[0].Title);
        Assert.Equal("#111111", cfg.Get().Display.Accent);
        Assert.Equal([7], File.ReadAllBytes(Path.Combine(_dir, "wallpaper.jpg")));
        Assert.Equal("de", cfg.Get().Display.Language);

        Assert.NotNull(profiles.Reset(null));
        Assert.NotNull(profiles.Reset("look"));
    }

    [Fact]
    public void Reset_keeps_what_it_replaced_in_a_backup_that_is_not_a_profile()
    {
        var cfg = Store("Work", "#111111");
        var profiles = new ProfileStore(cfg, _dir);
        var live = JsonNode.Parse(File.ReadAllText(ConfigPath))!.AsObject();
        live["shortcuts"] = new JsonArray(new JsonObject { ["id"] = "postman", ["label"] = "Postman", ["cmd"] = "open", ["args"] = "-a Postman" });
        Assert.Null(cfg.Save(live.ToJsonString()));
        profiles.List();

        Assert.Null(profiles.Reset("shortcuts"));
        var backup = profiles.BackupFile(profiles.Active, "shortcuts")!;
        var kept = JsonNode.Parse(File.ReadAllText(backup))!.AsArray();
        Assert.Equal("-a Postman", Assert.Single(kept)!["args"]!.GetValue<string>());

        Assert.Null(profiles.Reset("pages"));
        var pages = JsonNode.Parse(File.ReadAllText(profiles.BackupFile(profiles.Active, "pages")!))!.AsArray();
        Assert.Equal("Work", pages[0]!["title"]!.GetValue<string>());
        Assert.Single(profiles.List().Items); // the backups are not listed as profiles
    }

    [Fact]
    public void Each_profile_keeps_its_own_shortcuts_and_a_reset_brings_the_starting_ones()
    {
        var cfg = Store("Work", "#111111");
        var profiles = new ProfileStore(cfg, _dir);
        var live = JsonNode.Parse(File.ReadAllText(ConfigPath))!.AsObject();
        live["shortcuts"] = new JsonArray(new JsonObject { ["id"] = "slack", ["label"] = "Slack", ["cmd"] = "open" });
        Assert.Null(cfg.Save(live.ToJsonString()));
        profiles.List();

        Assert.Null(profiles.Create("Game", blank: false));
        live = JsonNode.Parse(File.ReadAllText(ConfigPath))!.AsObject();
        live["shortcuts"] = new JsonArray(new JsonObject { ["id"] = "steam", ["label"] = "Steam", ["cmd"] = "open" });
        Assert.Null(cfg.Save(live.ToJsonString()));

        Assert.Null(profiles.Use("default"));
        Assert.Equal("slack", Assert.Single(cfg.Get().Shortcuts).Id);
        Assert.Null(profiles.Use("game"));
        Assert.Equal("steam", Assert.Single(cfg.Get().Shortcuts).Id);

        Assert.Null(profiles.Reset("shortcuts"));
        Assert.Contains(cfg.Get().Shortcuts, s => s.Id == "lock");
        Assert.Null(profiles.Use("default"));
        Assert.Equal("slack", Assert.Single(cfg.Get().Shortcuts).Id);
    }

    [Fact]
    public void A_profile_saved_without_shortcuts_keeps_the_ones_in_use()
    {
        var cfg = Store("Work", "#111111");
        var profiles = new ProfileStore(cfg, _dir);
        profiles.List();
        File.WriteAllText(Path.Combine(_dir, "page-profiles", "old.json"), """{"name":"Old","pages":[{"id":"o","title":"Old","widgets":[]}],"look":{}}""");
        var live = JsonNode.Parse(File.ReadAllText(ConfigPath))!.AsObject();
        live["shortcuts"] = new JsonArray(new JsonObject { ["id"] = "slack", ["label"] = "Slack", ["cmd"] = "open" });
        Assert.Null(cfg.Save(live.ToJsonString()));
        Assert.Null(profiles.Use("old"));
        Assert.Equal("Old", cfg.Get().Pages[0].Title);
        Assert.Equal("slack", Assert.Single(cfg.Get().Shortcuts).Id);
    }
}
