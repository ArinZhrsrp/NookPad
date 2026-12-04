using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Nookpad.Agent;
using Xunit;

public class PairingTests
{
    [Fact]
    public void Claim_WorksOnceForTheCurrentCode()
    {
        var codes = new PairingCodes();
        var (code, _) = codes.Start(1_000);
        Assert.True(codes.Claim(code, 2_000));
        Assert.False(codes.Claim(code, 3_000)); // one phone per code
        Assert.Equal(1, codes.Claims);
    }

    [Fact]
    public void Claim_RefusesAnExpiredCode()
    {
        var codes = new PairingCodes();
        var (code, expiresAt) = codes.Start(1_000);
        Assert.False(codes.Claim(code, expiresAt + 1));
    }

    [Fact]
    public void Claim_DropsTheCodeAfterTooManyWrongTries()
    {
        var codes = new PairingCodes();
        var (code, _) = codes.Start(0);
        for (var i = 0; i < PairingCodes.MaxFailures; i++) Assert.False(codes.Claim("wrong-code-xxxxxxxx", 1));
        Assert.False(codes.Claim(code, 2));
    }

    [Fact]
    public void Start_MakesACodeThePhoneAppsAccept()
    {
        var (code, _) = new PairingCodes().Start(0);
        Assert.Matches("^[A-Za-z0-9_-]{16,64}$", code); // the phone apps refuse anything else
    }

    [Fact]
    public void Link_CarriesTheFieldsThePhoneAppsRead()
    {
        var link = PairingCodes.Link("My Mac", new string('a', 64), 8776, ["192.168.1.5", "100.64.0.2"], "CODE_code-1234567");
        Assert.Equal("nookpad://pair?v=1&pc=My%20Mac&fp=" + new string('a', 64) + "&port=8776&h=192.168.1.5,100.64.0.2&c=CODE_code-1234567", link);
    }

    [Fact]
    public void Check_IsTheFingerprintsStartInTwoGroups() => Assert.Equal("A4A0 C4F5", PairingCodes.Check("a4a0c4f5e52df1451aec"));

    // the same reference value is checked by the iOS and Android apps' tests
    private const string Fp = "a4a0c4f5e52df1451aecc8888a932e319f20a2aae3e132d9b2838b0d2f764bb3";

    [Fact]
    public void Proof_IsHmacOfThePinOverTheFingerprint() =>
        Assert.Equal("f958c122bf8910ca23adcc9a13dfca333bd587d730bcf61d4cd7b7295ed0eb90", PairingCodes.Proof("482913", Fp));

    [Fact]
    public void StartPin_IsSixDigits() => Assert.Matches("^[0-9]{6}$", new PairingCodes().StartPin(0).Pin);

    [Fact]
    public void ClaimPin_WorksOnceWithTheRightProof()
    {
        var codes = new PairingCodes();
        var (pin, _) = codes.StartPin(0);
        Assert.True(codes.ClaimPin(PairingCodes.Proof(pin, Fp), Fp, 1));
        Assert.False(codes.ClaimPin(PairingCodes.Proof(pin, Fp), Fp, 2)); // one phone per PIN
    }

    [Fact]
    public void ClaimPin_RefusesAProofMadeForAnotherCertificate()
    {
        // a phone that pinned a look-alike computer's certificate proves the PIN for that certificate, not this one
        var codes = new PairingCodes();
        var (pin, _) = codes.StartPin(0);
        Assert.False(codes.ClaimPin(PairingCodes.Proof(pin, new string('b', 64)), Fp, 1));
    }

    [Fact]
    public void ClaimPin_EndsAfterFiveMissesOrTwoMinutes()
    {
        var codes = new PairingCodes();
        var (pin, _) = codes.StartPin(0);
        for (var i = 0; i < PairingCodes.PinMaxFailures; i++) Assert.False(codes.ClaimPin(new string('0', 64), Fp, 1));
        Assert.False(codes.ClaimPin(PairingCodes.Proof(pin, Fp), Fp, 2));

        var (pin2, expiresAt) = codes.StartPin(0);
        Assert.False(codes.ClaimPin(PairingCodes.Proof(pin2, Fp), Fp, expiresAt + 1));
    }

    [Fact]
    public void BonjourTxt_CarriesWhatAPairingLinkCarries()
    {
        var txt = Bonjour.Txt("My Mac", Fp, 8776, ["192.168.1.5", "100.64.0.2"]);
        Assert.Equal("1", txt["v"]);
        Assert.Equal("My Mac", txt["pc"]);
        Assert.Equal(Fp, txt["fp"]);
        Assert.Equal("8776", txt["port"]);
        Assert.Equal("192.168.1.5,100.64.0.2", txt["h"]);
    }
}

public class LanTests
{
    [Theory]
    [InlineData("Bearer secret", true)]
    [InlineData("Bearer secrets", false)]
    [InlineData("bearer secret", false)]
    [InlineData("secret", false)]
    [InlineData(null, false)]
    public void Authorized_NeedsTheExactKey(string? header, bool expected) => Assert.Equal(expected, Lan.Authorized(header, "secret"));

    [Fact]
    public void Authorized_RefusesWhenNoKeyIsSet() => Assert.False(Lan.Authorized("Bearer ", ""));

    [Fact]
    public void Certificate_IsKeptBetweenStarts()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nookpad-test-" + Guid.NewGuid());
        try
        {
            var first = Lan.Fingerprint(Lan.Certificate(dir));
            var second = Lan.Fingerprint(Lan.Certificate(dir));
            Assert.Equal(first, second); // a new certificate would break every pairing
            Assert.Matches("^[0-9a-f]{64}$", first);
        }
        finally { Directory.Delete(dir, true); }
    }
}

public class ConfigTests
{
    [Fact]
    public void Load_MakesAKeyOnceAndKeepsIt()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nookpad-test-" + Guid.NewGuid());
        try
        {
            var a = Config.Load(dir);
            var b = Config.Load(dir);
            Assert.False(string.IsNullOrEmpty(a.Token));
            Assert.Equal(a.Token, b.Token);
            Assert.Equal(8776, b.LanPort);
        }
        finally { Directory.Delete(dir, true); }
    }
}

public class StatsTests
{
    [Fact]
    public void MacUsedMemory_CountsAppWiredAndCompressedPages()
    {
        const string vm = """
            Mach Virtual Memory Statistics: (page size of 16384 bytes)
            Pages free:                               10000.
            Pages active:                            200000.
            Pages wired down:                        100000.
            Pages purgeable:                          20000.
            Anonymous pages:                         300000.
            Pages occupied by compressor:             50000.
            """;
        Assert.Equal((300000L - 20000 + 100000 + 50000) * 16384, SystemStats.MacUsedMemory(vm));
    }

    [Fact]
    public void ParseGpu_TakesTheBusiestGpu()
    {
        const string ioreg = """
            "PerformanceStatistics" = {"Device Utilization %"=12,"Renderer Utilization %"=10}
            "PerformanceStatistics" = {"Device Utilization %"=37}
            """;
        Assert.Equal(37, SystemStats.ParseGpu(ioreg));
        Assert.Null(SystemStats.ParseGpu(""));
    }
}

#if !WINDOWS
public class MacMediaTests
{
    [Fact]
    public void Parse_ReadsNowplayingCli()
    {
        const string json = """
            {"kMRMediaRemoteNowPlayingInfoTitle":"Menyesal","kMRMediaRemoteNowPlayingInfoArtist":"6ixth Sense",
             "kMRMediaRemoteNowPlayingInfoAlbum":"+ - x /","kMRMediaRemoteNowPlayingInfoDuration":266.36,
             "kMRMediaRemoteNowPlayingInfoElapsedTime":12.5,"kMRMediaRemoteNowPlayingInfoPlaybackRate":1,
             "kMRMediaRemoteNowPlayingInfoClientBundleIdentifier":"com.google.Chrome"}
            """;
        var now = MacMedia.Parse(json);
        Assert.Equal("Chrome", now.App);
        Assert.Equal("Menyesal", now.Title);
        Assert.Equal("6ixth Sense", now.Artist);
        Assert.True(now.Playing);
        Assert.Equal(12_500, now.PositionMs);
        Assert.Equal(266_360, now.DurationMs);
    }

    [Fact]
    public void Parse_NothingWithoutATitle() => Assert.Equal(NowPlaying.Nothing, MacMedia.Parse("""{"kMRMediaRemoteNowPlayingInfoPlaybackRate":0}"""));

    [Fact]
    public void Parse_KeepsTheCoverArt()
    {
        byte[]? kept = null;
        var now = MacMedia.Parse("""{"kMRMediaRemoteNowPlayingInfoTitle":"T","kMRMediaRemoteNowPlayingInfoArtworkData":"AQID"}""",
            (data, type) => { kept = data; return "key1"; });
        Assert.Equal([1, 2, 3], kept);
        Assert.Equal("key1", now.ArtKey);
    }
}
#endif

public class LoginItemTests
{
    [Fact]
    public void Plist_StartsTheGivenProgramAndReadsBack()
    {
        var text = LoginItem.PlistText("/Users/a & b/Nookpad/app/NookpadAgent");
        Assert.Contains("<string>my.nookpad.agent</string>", text);
        Assert.Contains("<key>RunAtLoad</key><true/>", text);
        Assert.Contains("/opt/homebrew/bin", text); // nowplaying-cli from Homebrew
        Assert.Equal("/Users/a & b/Nookpad/app/NookpadAgent", LoginItem.PlistProgram(text));
    }

#if !WINDOWS
    [Fact]
    public void Set_WritesAndRemovesTheLaunchAgent()
    {
        if (!OperatingSystem.IsMacOS()) return;
        var saved = LoginItem.MacPlist;
        var dir = Path.Combine(Path.GetTempPath(), "nookpad-test-" + Guid.NewGuid());
        LoginItem.MacPlist = Path.Combine(dir, "my.nookpad.agent.plist");
        try
        {
            Assert.False(LoginItem.Enabled);
            Assert.Null(LoginItem.Set(true));
            Assert.True(LoginItem.Enabled);
            Assert.Equal(Environment.ProcessPath, LoginItem.Target());
            Assert.Null(LoginItem.Set(false));
            Assert.False(LoginItem.Enabled);
        }
        finally { LoginItem.MacPlist = saved; if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
#endif
}

public class TailscaleCertTests
{
    [Fact]
    public void ParseStatus_ReadsNameAndWhetherHttpsIsOn()
    {
        const string on = """{"BackendState":"Running","Self":{"DNSName":"desk.tail1.ts.net."},"CertDomains":["desk.tail1.ts.net"]}""";
        const string off = """{"BackendState":"Running","Self":{"DNSName":"desk.tail1.ts.net."},"CertDomains":null}""";
        const string stopped = """{"BackendState":"Stopped","Self":{"DNSName":"desk.tail1.ts.net."}}""";
        Assert.Equal(("desk.tail1.ts.net", true), TailscaleCert.ParseStatus(on));
        Assert.Equal(("desk.tail1.ts.net", false), TailscaleCert.ParseStatus(off));
        Assert.Equal(((string?)null, false), TailscaleCert.ParseStatus(stopped));
        Assert.Equal(((string?)null, false), TailscaleCert.ParseStatus("not json"));
        Assert.Equal(((string?)null, false), TailscaleCert.ParseStatus(null));
    }

    [Fact]
    public void FromPem_LoadsTheLeafWithItsKeyAndTheIntermediate()
    {
        using var rootKey = ECDsa.Create(); using var midKey = ECDsa.Create(); using var leafKey = ECDsa.Create();
        static CertificateRequest Req(string cn, ECDsa key, bool ca)
        {
            var r = new CertificateRequest(cn, key, HashAlgorithmName.SHA256);
            r.CertificateExtensions.Add(new X509BasicConstraintsExtension(ca, false, 0, true));
            if (ca) r.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign, true));
            return r;
        }
        var from = DateTimeOffset.UtcNow.AddDays(-1);
        using var root = Req("CN=Test Root", rootKey, true).CreateSelfSigned(from, from.AddDays(400));
        using var mid = Req("CN=Test Intermediate", midKey, true).Create(root, from, from.AddDays(300), [5, 6, 7, 8]);
        using var midWithKey = mid.CopyWithPrivateKey(midKey);
        var notAfter = DateTimeOffset.UtcNow.AddDays(90);
        using var leaf = Req("CN=desk.tail1.ts.net", leafKey, false).Create(midWithKey, from, notAfter, [1, 2, 3, 4]);
        // what `tailscale cert --cert-file - --key-file -` prints: the chain without its root, leaf first, then the key
        var pem = leaf.ExportCertificatePem() + "\n" + mid.ExportCertificatePem() + "\n" + leafKey.ExportPkcs8PrivateKeyPem() + "\n";

        var made = TailscaleCert.FromPem(pem);
        Assert.NotNull(made);
        Assert.Equal(leaf.Thumbprint, made.Value.Context.TargetCertificate.Thumbprint);
        Assert.True(made.Value.Context.TargetCertificate.HasPrivateKey);
        Assert.Contains(made.Value.Context.IntermediateCertificates, c => c.Thumbprint == mid.Thumbprint);
        Assert.InRange((made.Value.Expires - notAfter).Duration().TotalSeconds, 0, 1);
        Assert.Null(TailscaleCert.FromPem("garbage"));
    }

    [Fact]
    public void For_GivesNothingBeforeACertificateIsReady()
    {
        var ts = new TailscaleCert();
        Assert.Null(ts.For("desk.tail1.ts.net"));
        Assert.Null(ts.For(null));
    }
}

public class PhoneInstallTests
{
    [Fact]
    public void ParseDevices_ReadsSerialStateAndModel()
    {
        const string text = "* daemon started successfully\nList of devices attached\n" +
            "10AC1D2E3F\tdevice usb:1-1 product:PD2111 model:V2111_A device:2111 transport_id:3\n" +
            "R58N12345\tunauthorized usb:1-2 transport_id:4\n" +
            "emulator-5554\tdevice product:sdk_gphone64_arm64 model:sdk_gphone64_arm64 device:emu64a transport_id:1\n\n";
        var phones = PhoneInstall.ParseDevices(text);
        Assert.Equal(3, phones.Count);
        Assert.Equal(new PhoneInstall.Phone("10AC1D2E3F", "device", "V2111 A"), phones[0]);
        Assert.Equal(new PhoneInstall.Phone("R58N12345", "unauthorized", null), phones[1]);
        Assert.Equal("emulator-5554", phones[2].Serial);
        Assert.Empty(PhoneInstall.ParseDevices("List of devices attached\n\n"));
    }

    [Theory]
    [InlineData("Failure [INSTALL_FAILED_UPDATE_INCOMPATIBLE: signatures do not match]", "Uninstall")]
    [InlineData("Failure [INSTALL_FAILED_USER_RESTRICTED: Install canceled by user]", "Install via USB")]
    [InlineData("Failure [INSTALL_FAILED_VERIFICATION_FAILURE]", "Verify apps over USB")]
    [InlineData("adb: device unauthorized.", "Allow")]
    [InlineData("something new\nFailure [WHATEVER]", "Failure [WHATEVER]")]
    public void Explain_SaysWhatToDo(string output, string expected) => Assert.Contains(expected, PhoneInstall.Explain(output));
}

public class ClaudeUsageTests
{
    [Fact]
    public void ParsesTheLimitsList()
    {
        using var doc = System.Text.Json.JsonDocument.Parse("""
            {"limits":[{"kind":"session","percent":42.5,"resets_at":"2026-12-02T15:00:00Z"},
                       {"kind":"weekly_all","percent":10,"resets_at":"2026-12-07T00:00:00Z"},
                       {"kind":"weekly_scoped","percent":3,"scope":{"model":{"display_name":"Opus"}}}],
             "extra_usage":{"is_enabled":true,"utilization":7}}
            """);
        var limits = ClaudeUsage.Parse(doc.RootElement);
        Assert.Equal(["session", "weekly", "weekly_scoped"], limits.Select(l => l.Kind));
        Assert.Equal(["5-hour session", "Weekly", "Weekly · Opus"], limits.Select(l => l.Label));
        Assert.Equal("Opus", limits[2].Model);
        Assert.Equal(42.5, limits[0].Percent);
        Assert.Equal(new DateTimeOffset(2026, 12, 2, 15, 0, 0, TimeSpan.Zero), limits[0].ResetsAt);
        Assert.Equal(18000, limits[0].WindowSeconds);
        Assert.Null(limits[2].ResetsAt);
        Assert.Equal(7, ClaudeUsage.Extra(doc.RootElement));
    }

    [Fact]
    public void ParsesTheOlderFields()
    {
        using var doc = System.Text.Json.JsonDocument.Parse("""{"five_hour":{"utilization":80,"resets_at":"2026-12-02T15:00:00+00:00"},"seven_day":{"utilization":20}}""");
        var limits = ClaudeUsage.Parse(doc.RootElement);
        Assert.Equal([80.0, 20.0], limits.Select(l => l.Percent));
        Assert.Null(ClaudeUsage.Extra(doc.RootElement));
    }

    [Fact]
    public void TakesOnlyATokenThatHasNotExpired()
    {
        const string good = """{"claudeAiOauth":{"accessToken":"t","expiresAt":2000,"subscriptionType":"team"}}""";
        Assert.Equal(("t", "Team"), ClaudeUsage.FromJson(good, nowMs: 1000));
        Assert.Null(ClaudeUsage.FromJson(good, nowMs: 3000));
        Assert.Null(ClaudeUsage.FromJson("""{"claudeAiOauth":{}}"""));
        Assert.Null(ClaudeUsage.FromJson("not json"));
        Assert.Null(ClaudeUsage.FromJson(null));
    }
}

public class MacAppListTests
{
    [Fact]
    public void KeepsOnlyAppsWithADockIcon()
    {
        const string text = """
             5) "Dock" ASN:0x0-0xd00d:
                pid = 649 type="UIElement" flavor=4 Version="2427.6" fileType="APPL"
            10) "Finder" ASN:0x0-0x12012:
                bundleID="com.apple.finder"
                pid = 656 type="Foreground" flavor=3 Version="1828.6.1" fileType="FNDR"
            12) "ViewBridgeAuxiliary" ASN:0x0-0x14014:
                pid = 716 !signalled type="BackgroundOnly" flavor=2
            20) "Google Chrome" ASN:0x0-0x20020:
                pid = 900 type="Foreground" flavor=3
            """;
        Assert.Equal([(656, "Finder"), (900, "Google Chrome")], Nookpad.Agent.MacWindowMover.ParseApps(text));
    }
}

public class PanelLayoutTests
{
    [Fact]
    public void NothingGivesTheOriginalPanel()
    {
        var d = PanelLayouts.Normalize(null);
        Assert.Equal(["Home", "AI quotas", "System", "Processes", "Shortcuts", "Music", "Focus", "World"], d.Pages.Select(p => p.Title));
        Assert.Equal(6, d.Pages[0].Widgets.Count);
        Assert.Equal("glass", d.Style.Material);
    }

    [Fact]
    public void KeepsOnlyAKnownLanguage()
    {
        PanelLayout With(string? l) => new([new("A", [])], new PanelStyle(), l!);
        Assert.Equal("ms", PanelLayouts.Normalize(With("ms")).Language);
        Assert.Equal("en", PanelLayouts.Normalize(With("en")).Language);
        Assert.Equal("auto", PanelLayouts.Normalize(With("auto")).Language);
        Assert.Equal("en", PanelLayouts.Normalize(With("xx")).Language);
        Assert.Equal("en", PanelLayouts.Normalize(With(null)).Language);
        Assert.Equal("en", PanelLayouts.Default().Language);
    }

    [Fact]
    public void CleansWhatComesIn()
    {
        var sent = new PanelLayout(
            [new("  ", [new("cpu", 0, 0, 3, 3), new("nope", 3, 0, 3, 3), new("cpu", 6, 0, 3, 3), new("ram", 2, 2, 3, 3), new("music", 10, 5, 6, 9)], Shown: false),
             new(new string('x', 40), [new("music", 0, 0, 4, 4), new("tabs", 0, 0, 12, 6)])],
            new PanelStyle(Material: "wood", Radius: 99, Accent: "red", Cpu: "#ABCDEF", Background: "custom", BgImage: "http://example.com/a.jpg"));
        var clean = PanelLayouts.Normalize(sent);
        Assert.Equal("Page 1", clean.Pages[0].Title);
        Assert.False(clean.Pages[0].Shown);
        Assert.True(PanelLayouts.Normalize(new([new("A", [], Shown: false)], new PanelStyle())).Pages[0].Shown);   // one page is always shown
        // unknown, repeated and overlapping widgets dropped; one too big is pulled into the grid
        Assert.Equal(["cpu", "music"], clean.Pages[0].Widgets.Select(w => w.Type));
        Assert.Equal(new PanelWidget("music", 6, 0, 6, 6), clean.Pages[0].Widgets[1]);
        Assert.Equal(["tabs"], clean.Pages[1].Widgets.Select(w => w.Type));   // music is already on page 1
        Assert.Equal(PanelLayouts.MaxTitle, clean.Pages[1].Title.Length);
        Assert.Equal("glass", clean.Style.Material);
        Assert.Equal(32, clean.Style.Radius);
        Assert.Equal("#f6bcd6", clean.Style.Accent);
        Assert.Equal("#abcdef", clean.Style.Cpu);
        Assert.Equal("image", clean.Style.Background);
        Assert.Null(clean.Style.BgImage);
    }

    [Fact]
    public void KeepsAPictureAndAtMostEightPages()
    {
        var pages = Enumerable.Range(1, 12).Select(i => new PanelPage("P" + i, [])).ToList();
        var clean = PanelLayouts.Normalize(new(pages, new PanelStyle(Background: "custom", BgImage: "data:image/jpeg;base64,AAAA")));
        Assert.Equal(PanelLayouts.MaxPages, clean.Pages.Count);
        Assert.Equal("data:image/jpeg;base64,AAAA", clean.Style.BgImage);
    }

    [Fact]
    public void SavesLoadsAndVersions()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nookpad-layout-" + Guid.NewGuid().ToString("N"));
        try
        {
            var saved = PanelLayouts.Save(new([new("Satu", [new("claude", 0, 0, 12, 6)])], new PanelStyle(Radius: 4)), dir);
            var loaded = PanelLayouts.Load(dir);
            Assert.Equal("Satu", loaded.Pages[0].Title);
            Assert.Equal(4, loaded.Style.Radius);
            Assert.Equal(PanelLayouts.Version(saved), PanelLayouts.Version(loaded));
            Assert.NotEqual(PanelLayouts.Version(saved), PanelLayouts.Version(PanelLayouts.Default()));
            PanelLayouts.Reset(dir);
            Assert.Equal(8, PanelLayouts.Load(dir).Pages.Count);
        }
        finally { try { Directory.Delete(dir, true); } catch { } }
    }
}

public class DevicesTests
{
    [Fact]
    public void TellsAppsAndBrowsersApart()
    {
        var android = Devices.Identify("abc", "vivo V2248", null, "Dalvik/2.1.0", "192.168.1.52");
        Assert.Equal(("vivo V2248", "App Android"), (android.Name, android.Kind));
        Assert.StartsWith("app:", android.Id);
        Assert.DoesNotContain("abc", android.Id);                                  // the device id is kept only as a hash
        Assert.Equal(android.Id, Devices.Identify("abc", "vivo V2248", null, null, "10.0.0.9").Id);  // same phone, new address

        var iphone = Devices.Identify("xyz", null, "ios", null, "192.168.1.60");
        Assert.Equal(("iPhone", "App iOS"), (iphone.Name, iphone.Kind));

        var safari = Devices.Identify(null, null, null, "Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 Version/18.0 Mobile/15E148 Safari/604.1", "192.168.1.61");
        Assert.Equal(("iPhone · Safari", "Browser"), (safari.Name, safari.Kind));
        var chrome = Devices.Identify(null, null, null, "Mozilla/5.0 (Linux; Android 14) AppleWebKit/537.36 Chrome/131.0 Mobile Safari/537.36", "192.168.1.61");
        Assert.Equal("Android · Chrome", chrome.Name);
        Assert.NotEqual(safari.Id, chrome.Id);
    }

    [Fact]
    public void RemembersAndForgets()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nookpad-devices-" + Guid.NewGuid().ToString("N"));
        try
        {
            var ctx = new Microsoft.AspNetCore.Http.DefaultHttpContext();
            ctx.Request.Headers["X-Nookpad-Device"] = "d1"; ctx.Request.Headers["X-Nookpad-Model"] = "Pixel 9";
            var d = new Devices(dir);
            var id = d.Seen(ctx.Request, "192.168.1.5");
            Assert.True(d.List().Single().Online);
            var again = new Devices(dir);                         // kept across restarts
            Assert.Equal("Pixel 9", again.List().Single().Name);
            again.Remove(id);
            Assert.False(again.Any());
            d.Seen(ctx.Request, "192.168.1.5"); d.Clear();
            Assert.Empty(new Devices(dir).List());
        }
        finally { try { Directory.Delete(dir, true); } catch { } }
    }
}

public class CalendarFeedTests
{
    private static List<CalEvent> Parse(string body, string from = "2026-12-01T00:00:00Z", string to = "2026-12-31T00:00:00Z") =>
        CalendarFeed.Parse("BEGIN:VCALENDAR\r\n" + body.Replace("\n", "\r\n") + "\r\nEND:VCALENDAR", "Work", DateTimeOffset.Parse(from), DateTimeOffset.Parse(to)).OrderBy(e => e.Start).ToList();

    [Fact]
    public void ReadsOneEventWithFoldedLines()
    {
        var e = Parse("BEGIN:VEVENT\nDTSTART:20261203T090000Z\nDTEND:20261203T100000Z\nSUMMARY:Stand\n up\\, daily\nLOCATION:Room 4\nEND:VEVENT").Single();
        Assert.Equal("Standup, daily", e.Title);
        Assert.Equal(new DateTimeOffset(2026, 12, 3, 9, 0, 0, TimeSpan.Zero), e.Start);
        Assert.Equal(TimeSpan.FromHours(1), e.End - e.Start);
        Assert.Equal("Room 4", e.Location); Assert.False(e.AllDay);
    }

    [Fact]
    public void AllDayAndOutsideTheWindow()
    {
        var all = Parse("BEGIN:VEVENT\nDTSTART;VALUE=DATE:20261205\nDTEND;VALUE=DATE:20261206\nSUMMARY:Holiday\nEND:VEVENT\nBEGIN:VEVENT\nDTSTART:20270105T090000Z\nSUMMARY:Later\nEND:VEVENT\nBEGIN:VEVENT\nDTSTART:20261110T090000Z\nSUMMARY:Earlier\nEND:VEVENT");
        Assert.Equal(["Holiday"], all.Select(e => e.Title)); Assert.True(all[0].AllDay);
    }

    [Fact]
    public void ExpandsRepeats()
    {
        var weekly = Parse("BEGIN:VEVENT\nDTSTART:20261201T090000Z\nRRULE:FREQ=WEEKLY;BYDAY=TU,TH\nSUMMARY:Gym\nEND:VEVENT");
        Assert.Equal([1, 3, 8, 10, 15, 17, 22, 24, 29], weekly.Select(e => e.Start.Day));
        var daily = Parse("BEGIN:VEVENT\nDTSTART:20261201T090000Z\nRRULE:FREQ=DAILY;COUNT=3\nEXDATE:20261202T090000Z\nSUMMARY:Pill\nEND:VEVENT");
        Assert.Equal([1, 3], daily.Select(e => e.Start.Day));
        var monthly = Parse("BEGIN:VEVENT\nDTSTART:20261031T090000Z\nRRULE:FREQ=MONTHLY\nSUMMARY:Rent\nEND:VEVENT", "2026-11-01T00:00:00Z", "2027-01-31T00:00:00Z");
        Assert.Equal(["2026-12-31"], monthly.Select(e => e.Start.ToString("yyyy-MM-dd")));   // no 31st in November
        var until = Parse("BEGIN:VEVENT\nDTSTART:20261201T090000Z\nRRULE:FREQ=DAILY;UNTIL=20261203T235959Z\nSUMMARY:Short\nEND:VEVENT");
        Assert.Equal([1, 2, 3], until.Select(e => e.Start.Day));
    }

    [Fact]
    public void SkipsCancelledAndBadEvents()
    {
        Assert.Empty(Parse("BEGIN:VEVENT\nDTSTART:20261203T090000Z\nSTATUS:CANCELLED\nSUMMARY:No\nEND:VEVENT\nBEGIN:VEVENT\nSUMMARY:No start\nEND:VEVENT"));
    }

    [Fact]
    public void KeepsOnlyUsableSettings()
    {
        var s = PanelLayouts.CleanSettings(new(new("", 3.1234567, 101.5), "x", "nope", 0, 999, 5,
            [new("", "https://example.com/a.ics"), new("Bad", "javascript:alert(1)"), new("Local", "file:///etc/passwd")]));
        Assert.Equal("3.12, 101.5", s.Place!.Name); Assert.Equal(3.1235, s.Place.Lat);
        Assert.Equal("c", s.Units); Assert.Equal("jakim", s.Prayer);
        Assert.Equal((1, 180, 5), (s.PomodoroWork, s.PomodoroShort, s.PomodoroLong));
        Assert.Equal(["example.com"], s.Calendars!.Select(c => c.Name));
        Assert.Null(PanelLayouts.CleanSettings(new(new("Nowhere", 95, 0))).Place);
    }

    [Fact]
    public void KeepsOnlySafeShortcuts()
    {
        var list = PanelLayouts.CleanShortcuts([
            new("Notes", "app", "Notes"), new("Evil", "app", "/bin/sh"), new("Flag", "app", "-a"), new("Web", "url", "https://example.com"),
            new("Js", "url", "javascript:alert(1)"), new("File", "url", "file:///etc/passwd"), new("Play", "media", "playpause"),
            new("Bad", "media", "rm"), new("", "volume", "mute"), new("Sh", "shell", "ls")]);
        Assert.Equal(["Notes", "Web", "Play", "mute"], list.Select(x => x.Label));
        Assert.Equal(24, PanelLayouts.CleanShortcuts(Enumerable.Range(0, 40).Select(i => new PanelShortcut("A" + i, "app", "Notes")).ToList()).Count);
    }

    [Fact]
    public void ProtectsSystemProcesses()
    {
        Assert.True(ComputerTools.IsProtected(1, "launchd"));
        Assert.True(ComputerTools.IsProtected(500, "Finder"));
        Assert.True(ComputerTools.IsProtected(Environment.ProcessId, "anything"));
        Assert.False(ComputerTools.IsProtected(4242, "Safari"));
    }

    [Fact]
    public void ReadsBluetoothBatteries()
    {
        var json = """{"SPBluetoothDataType":[{"device_connected":[{"AirPods":{"device_minorType":"Headphones","device_batteryLevelLeft":"80%","device_batteryLevelRight":"75%","device_batteryLevelCase":"50%"}},{"Mouse":{"device_batteryLevelMain":"60%"}},{"NoBattery":{"device_address":"x"}}]}]}""";
        var items = ComputerTools.ParseBluetooth(json);
        Assert.Equal(["AirPods L", "AirPods R", "AirPods case", "Mouse"], items.Select(i => i.Name));
        Assert.Equal(60, items.Last().Percent);
        Assert.Empty(ComputerTools.ParseBluetooth("not json"));
    }

    [Fact]
    public void KeepsOnlyUsableRules()
    {
        var list = PanelLayouts.CleanRules([
            new("", true, "cpu", "500", "notify", "Hot"), new("x", true, "nope", "", "notify", "a"), new("y", true, "mic", "", "launch", "a"),
            new("z", true, "app", "", "notify", "a"), new("v", true, "value", "door=open", "notify", "Door"), new("w", true, "value", "bad cond", "notify", "a"),
            new("s", true, "camera", "", "shortcut", "99"), new("s2", false, "media", "", "shortcut", "3")]);
        Assert.Equal(["cpu → notify", "v", "s2"], list.Select(r => r.Name));
        Assert.Equal("100", list[0].WhenValue);
    }

    [Fact]
    public void ParsesKeyShortcuts()
    {
        var steps = Keys.Parse("cmd+shift+4, wait:200, esc")!;
        Assert.Equal(3, steps.Count); Assert.Equal(21, steps[0].Code); Assert.Equal(200, steps[1].WaitMs);
        Assert.Null(Keys.Parse("cmd+")); Assert.Null(Keys.Parse("rm -rf")); Assert.Null(Keys.Parse("wait:99999")); Assert.Null(Keys.Parse(""));
        Assert.NotNull(PanelLayouts.CleanShortcuts([new("Shot", "keys", "cmd+shift+4")]).FirstOrDefault());
        Assert.Empty(PanelLayouts.CleanShortcuts([new("Bad", "keys", "cmd+blah")]));
    }

    [Fact]
    public async Task RulesReadPushedValuesAndApprovals()
    {
        var e = new RuleEngine();
        e.Push("temp", "31"); e.Push("door", "Open");
        Assert.True(e.ValueMatches("temp>=30")); Assert.False(e.ValueMatches("temp<=30")); Assert.True(e.ValueMatches("door=open")); Assert.False(e.ValueMatches("none=1"));
        var ask = e.Ask("Bash", "ls", 5, CancellationToken.None);
        var card = ((System.Collections.IEnumerable)((dynamic)e.Live()).approvals).Cast<ApprovalCard>().Single();
        Assert.True(e.Answer(card.Id, true)); Assert.False(e.Answer("nope", true));
        Assert.True(await ask);
        e.Notify("  hi  ");
        Assert.Single(((System.Collections.IEnumerable)((dynamic)e.Live()).notices).Cast<Notice>());
    }

    [Fact]
    public void KeepsNavigationAndHtmlInRange()
    {
        var n = PanelLayouts.CleanNav(new(1, 99999, 500)); Assert.Equal((5, 3600, 120), (n.AutoSwitch, n.IdleHome, n.Standby));
        Assert.Equal((0, 0, 0), (PanelLayouts.CleanNav(new(-3, 0, 0)).AutoSwitch, 0, 0));
        Assert.Null(PanelLayouts.CleanSettings(new(Html: new string('x', 20_001))).Html);
        Assert.Equal("<b>hi</b>", PanelLayouts.CleanSettings(new(Html: "<b>hi</b>")).Html);
    }

    [Fact]
    public void ProfilesKeepSeparateSetups()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nookpad-prof-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new ProfileStore(dir);
            var work = PanelLayouts.Default() with { Language = "ms" };
            store.Ensure(work);
            Assert.Equal("default", store.Active);
            var id = store.Create("Home Desk", work, blank: true)!;
            Assert.Equal("home-desk", id); Assert.Equal(id, store.Active);
            // changing the active profile does not touch the other
            var home = PanelLayouts.Default() with { Language = "en", Pages = [new("Only", [new("cpu", 0, 0, 6, 6)])] };
            store.Sync(home);
            var back = store.Use("default", home)!;
            Assert.Equal("ms", back.Language); Assert.Equal(8, back.Pages.Count);
            Assert.Equal("Only", store.Use(id, back)!.Pages[0].Title);
            Assert.False(store.Rename(id, "  "));
            Assert.True(store.Rename(id, "Home"));
            Assert.Null(store.Use("../../etc/passwd", home));
            Assert.True(store.Delete("default").Ok); Assert.False(store.Delete(id).Ok);   // the last one stays
            Assert.Equal(id, store.List().Active);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    [Fact]
    public void EveryTemplateSurvivesCleaning()
    {
        var mine = PanelLayouts.Default() with { Language = "ms", Style = new PanelStyle(Accent: "#112233"), Settings = new(new("KL", 3.1, 101.7), Calendars: [new("c", "https://example.com/a.ics")]) };
        var cat = Templates.Catalog();
        foreach (var page in cat.Pages)
        {
            var (next, dropped) = Templates.AddPage(page.Id, PanelLayouts.Default() with { Pages = [new("Empty", [])] });
            Assert.NotNull(next);
            Assert.Equal(page.Widgets.Count, next!.Pages[^1].Widgets.Count + dropped);   // a lone page loses nothing to overlap
            Assert.Equal(0, dropped);
        }
        foreach (var setup in cat.Setups)
        {
            var applied = Templates.ApplySetup(setup.Id, mine)!;
            Assert.True(applied.Pages.Count >= 1); Assert.Contains(applied.Pages, p => p.Shown);
            Assert.All(applied.Pages, p => Assert.NotEmpty(p.Widgets));   // no page is left empty by a widget that may only be placed once
            Assert.Equal("ms", applied.Language); Assert.Equal("#112233", applied.Style.Accent);
            Assert.Equal("KL", applied.Settings!.Place!.Name); Assert.Single(applied.Settings.Calendars!);
        }
        Assert.Null(Templates.ApplySetup("nope", mine)); Assert.Null(Templates.AddPage("nope", mine).Layout);
        var pb = Templates.ApplySetup("default", mine)!;
        Assert.Equal(["Home", "AI quotas", "System", "Processes", "Shortcuts", "Music", "Focus", "World"], pb.Pages.Select(p => p.Title));
        Assert.False(pb.Pages[6].Shown); Assert.Equal(18, pb.Settings!.Shortcuts!.Count);
    }

    [Fact]
    public void KeepsOnlyKnownWidgetOptions()
    {
        var wide = new string('x', 80);
        var layout = PanelLayouts.Normalize(PanelLayouts.Default() with { Pages = [new("P", [
            new("gauge", 0, 0, 3, 3, new() { ["stat"] = " ram ", ["evil"] = "1" }), new("gauge", 3, 0, 3, 3, new() { ["stat"] = "cpu" }), new("push", 6, 0, 3, 3, new() { ["name"] = wide }),
            new("clock", 9, 0, 3, 3, new() { ["stat"] = "cpu" }), new("sun", 0, 3, 3, 3, new() { ["x"] = "y" }), new("crypto", 3, 3, 3, 3, new() { ["coin"] = "  " })])] });
        var w = layout.Pages[0].Widgets;
        Assert.Equal(6, w.Count);   // gauges repeat; each keeps its own choice
        Assert.Equal("ram", w[0].Options!["stat"]); Assert.False(w[0].Options!.ContainsKey("evil")); Assert.Equal("cpu", w[1].Options!["stat"]);
        Assert.Equal(40, w[2].Options!["name"].Length);
        Assert.Null(w[3].Options); Assert.Null(w[4].Options); Assert.Null(w[5].Options);   // a type without that option, or an empty one, keeps none
    }

    [Fact]
    public void PushedValuesKeepTimeAndInboxOutlivesBanner()
    {
        var engine = new RuleEngine();
        engine.Push("build", "green"); engine.Notify("Deployed");
        var json = System.Text.Json.JsonSerializer.Serialize(engine.Pushed(), new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.Contains("\"name\":\"build\"", json); Assert.Contains("\"value\":\"green\"", json); Assert.Contains("Deployed", json);
    }

    [Fact]
    public void KeepsIconsAndColoursOfShortcuts()
    {
        var list = PanelLayouts.CleanShortcuts([new("A", "app", "Notes", null, "📝", "#ABCDEF"), new("B", "app", "Notes", null, "x", "red"), new("L", "system", "lock"), new("Bad", "system", "rm")]);
        Assert.Equal(("📝", "#abcdef"), (list[0].Icon, list[0].Color)); Assert.Null(list[1].Color); Assert.Equal(3, list.Count);
        Assert.Equal(4, PanelLayouts.CleanZones(null).Count); Assert.Single(PanelLayouts.CleanZones([new("X", "Asia/Tokyo"), new("Y", "Nowhere/Land")]));
    }
}
