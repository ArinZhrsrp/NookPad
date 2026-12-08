using System.Text.Json;
using Nookpad.Agent;
using Xunit;

/// <summary>
/// The two Android APKs: Nookpad-&lt;v&gt;.apk (standard, no notification listener, what a browser downloads) and
/// Nookpad-full-&lt;v&gt;.apk (Phone bridge notifications, installed over USB). Each phone gets its own edition back.
/// </summary>
public class AppEditionTests
{
    private static UpdateService.Release Select(params string[] names)
    {
        var assets = string.Join(",", names.Select(n => $$"""{ "name": "{{n}}", "browser_download_url": "https://example.invalid/{{n}}" }"""));
        using var doc = JsonDocument.Parse($$"""{ "tag_name": "v1.2.0", "html_url": "https://example.invalid", "assets": [ {{assets}} ] }""");
        return UpdateService.SelectAssets(doc.RootElement, "osx-arm64");
    }

    [Fact]
    public void EachEditionGetsItsOwnApk()
    {
        var r = Select("Nookpad-full-1.2.0.apk", "Nookpad-1.2.0.apk", "Nookpad-1.2.0-osx-arm64.dmg");
        Assert.Equal("Nookpad-1.2.0.apk", UpdateService.AssetName(r.ApkFor(full: false)!));
        Assert.Equal("Nookpad-full-1.2.0.apk", UpdateService.AssetName(r.ApkFor(full: true)!));
        // the order of the assets does not matter
        r = Select("Nookpad-1.2.0.apk", "Nookpad-full-1.2.0.apk");
        Assert.Equal("Nookpad-1.2.0.apk", UpdateService.AssetName(r.ApkFor(full: false)!));
        Assert.Equal("Nookpad-full-1.2.0.apk", UpdateService.AssetName(r.ApkFor(full: true)!));
    }

    [Fact]
    public void AReleaseBeforeTheEditionsHasOneFullApk()
    {
        var r = Select("Nookpad-1.2.0.apk");
        Assert.Equal("Nookpad-1.2.0.apk", UpdateService.AssetName(r.ApkFor(full: true)!));
        Assert.Null(r.ApkFull);
    }

    [Theory]
    [InlineData("standard", "standard")]
    [InlineData("full", "full")]
    [InlineData("", "full")]      // an app older than the header is a full one
    [InlineData(null, "full")]
    [InlineData("STANDARD?", "full")]
    public void TheHeaderNamesTheEdition(string? header, string edition) =>
        Assert.Equal(edition, UpdateService.EditionOf(header));

    [Fact]
    public void APhoneKeepsItsEditionWhenUpdatedOverUsb()
    {
        const string standardDump = "Packages:\n  Package [my.nookpad.panel]\n    versionName=0.10.6\n    requested permissions:\n      android.permission.INTERNET\n";
        Assert.False(UpdateService.FullOn(standardDump, "standard"));
        // the phone's own dump wins over the header of another phone that spoke last
        Assert.True(UpdateService.FullOn(standardDump + "      android.permission.READ_CONTACTS\n", "standard"));
        Assert.True(UpdateService.FullOn("      my.nookpad.panel/.PhoneNotificationListener filter 1234\n", "standard"));
        // unsure: the full app, which over USB is never blocked
        Assert.True(UpdateService.FullOn(standardDump, null));
        Assert.True(UpdateService.FullOn("", "full"));
    }
}
