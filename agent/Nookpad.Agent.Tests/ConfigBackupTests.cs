using System.Text.Json.Nodes;
using Nookpad.Agent;
using Xunit;

/// <summary>Copies of config.json and the profiles: taken at start and before saves, at most every 10 minutes, the newest 40 kept.</summary>
public sealed class ConfigBackupTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("nookpad-backups-").FullName;
    private string ConfigPath => Path.Combine(_dir, "config.json");
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    private void Write(string label) => File.WriteAllText(ConfigPath, new JsonObject
    {
        ["shortcuts"] = new JsonArray(new JsonObject { ["id"] = "x", ["label"] = label, ["cmd"] = "open" }),
    }.ToJsonString());

    [Fact]
    public void A_copy_holds_the_settings_and_the_profiles()
    {
        Write("Postman");
        Directory.CreateDirectory(Path.Combine(_dir, "page-profiles"));
        File.WriteAllText(Path.Combine(_dir, "page-profiles", "work.json"), "{\"pages\":[]}");
        File.WriteAllText(Path.Combine(_dir, "page-profiles", "active.txt"), "work");
        File.WriteAllText(Path.Combine(_dir, "page-profiles", "work.wallpaper.jpg"), "big");

        var copy = ConfigBackups.Snapshot(ConfigPath, DateTimeOffset.Now)!;
        Assert.Contains("Postman", File.ReadAllText(Path.Combine(copy, "config.json")));
        Assert.True(File.Exists(Path.Combine(copy, "page-profiles", "work.json")));
        Assert.Equal("work", File.ReadAllText(Path.Combine(copy, "page-profiles", "active.txt")));
        Assert.False(File.Exists(Path.Combine(copy, "page-profiles", "work.wallpaper.jpg"))); // pictures are not copied
    }

    [Fact]
    public void At_most_one_copy_every_ten_minutes_unless_forced_and_only_the_newest_are_kept()
    {
        Write("a");
        var t = DateTimeOffset.Now.AddDays(-3);
        Assert.NotNull(ConfigBackups.Snapshot(ConfigPath, t));
        Assert.Null(ConfigBackups.Snapshot(ConfigPath, t.AddMinutes(5)));
        Assert.NotNull(ConfigBackups.Snapshot(ConfigPath, t.AddMinutes(5), force: true));
        Assert.NotNull(ConfigBackups.Snapshot(ConfigPath, t.AddMinutes(16)));
        Assert.Equal(3, ConfigBackups.List(_dir).Count);

        for (var i = 1; i <= ConfigBackups.Keep + 5; i++) ConfigBackups.Snapshot(ConfigPath, t.AddHours(i));
        var kept = ConfigBackups.List(_dir);
        Assert.Equal(ConfigBackups.Keep, kept.Count);
        Assert.Equal(t.AddHours(ConfigBackups.Keep + 5).ToUnixTimeSeconds(), kept[0].At.ToUnixTimeSeconds());
    }

    [Fact]
    public void Saving_keeps_the_settings_it_replaces()
    {
        Write("Postman");
        var store = new ConfigStore(ConfigPath);
        var live = JsonNode.Parse(File.ReadAllText(ConfigPath))!.AsObject();
        live["shortcuts"] = new JsonArray(new JsonObject { ["id"] = "lock", ["label"] = "Lock", ["cmd"] = "builtin:lock" });
        Assert.Null(store.Save(live.ToJsonString()));
        var copy = Assert.Single(ConfigBackups.List(_dir));
        Assert.Contains("Postman", File.ReadAllText(Path.Combine(copy.Path, "config.json")));
        Assert.DoesNotContain("Postman", File.ReadAllText(ConfigPath));
    }
}
