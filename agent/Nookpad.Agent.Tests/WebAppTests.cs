using System.Net;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Xml;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Https;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Nookpad.Agent;
using Xunit;

/// <summary>The certificates of the iPhone / iPad web app port: Apple's TLS rules, the profile, re-issue from the same CA.</summary>
public sealed class WebCaTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pb-webca-" + Guid.NewGuid());

    public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } }

    [Fact]
    public void TheCaIsALongLivedRootThatOnlySignsCertificates()
    {
        using var ca = WebCa.CreateCa("Desk PC", DateTimeOffset.UtcNow);
        var bc = ca.Extensions.OfType<X509BasicConstraintsExtension>().Single();
        Assert.True(bc.CertificateAuthority);
        Assert.True(bc.Critical);
        var ku = ca.Extensions.OfType<X509KeyUsageExtension>().Single();
        Assert.True(ku.KeyUsages.HasFlag(X509KeyUsageFlags.KeyCertSign));
        Assert.Equal(ca.Subject, ca.Issuer);
        Assert.Contains("CN=Nookpad (Desk PC)", ca.Subject);
        Assert.True((ca.NotAfter - ca.NotBefore).TotalDays > 3650);
        Assert.Equal("1.2.840.10045.4.3.2", ca.SignatureAlgorithm.Value); // ecdsa-with-SHA256
        Assert.Equal(256, ca.GetECDsaPublicKey()!.KeySize);
    }

    [Fact]
    public void TheServerCertificateMeetsApplesRulesAndChainsToTheCa()
    {
        var now = DateTimeOffset.UtcNow;
        using var ca = WebCa.CreateCa("PC", now);
        using var server = WebCa.IssueServer(ca, ["192.168.1.20", "100.101.102.103"], ["desk-pc", "desk-pc.local"], now);
        var san = server.Extensions.OfType<X509SubjectAlternativeNameExtension>().Single();
        Assert.Equal(["192.168.1.20", "100.101.102.103"], san.EnumerateIPAddresses().Select(i => i.ToString()).ToArray());
        Assert.Equal(["desk-pc", "desk-pc.local"], san.EnumerateDnsNames().ToArray());
        var eku = server.Extensions.OfType<X509EnhancedKeyUsageExtension>().Single();
        Assert.Contains(eku.EnhancedKeyUsages.Cast<Oid>(), o => o.Value == "1.3.6.1.5.5.7.3.1");
        Assert.False(server.Extensions.OfType<X509BasicConstraintsExtension>().Single().CertificateAuthority);
        var days = (server.NotAfter - server.NotBefore).TotalDays;
        Assert.True(days <= 398 && days >= 396, $"{days} days");
        Assert.True(days <= 825);
        Assert.Equal("1.2.840.10045.4.3.2", server.SignatureAlgorithm.Value);
        Assert.Equal(256, server.GetECDsaPublicKey()!.KeySize);
        Assert.True(server.HasPrivateKey);

        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(ca);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        Assert.True(chain.Build(server), string.Join(", ", chain.ChainStatus.Select(s => s.StatusInformation)));
        Assert.True(WebCa.Covers(server, ca, ["192.168.1.20"], ["desk-pc"], now));
        Assert.False(WebCa.Covers(server, ca, ["192.168.1.21"], [], now)); // a new address
        Assert.False(WebCa.Covers(server, ca, ["192.168.1.20"], [], now.AddDays(380))); // its end is near
        using var other = WebCa.CreateCa("PC", now);
        Assert.False(WebCa.Covers(server, other, ["192.168.1.20"], [], now)); // signed by another CA
    }

    [Fact]
    public void ANewAddressGetsANewServerCertificateFromTheSameCa()
    {
        var addresses = new List<string> { "192.168.1.20" };
        var ca = new WebCa(_dir, () => addresses.ToList(), () => ["desk-pc"]);
        var caPrint = ca.Ca.Thumbprint;
        var first = ca.Server(true);
        Assert.Same(first, ca.Server(true)); // nothing changed: the same certificate
        addresses.Add("100.101.102.103");
        var second = ca.Server(true);
        Assert.NotEqual(first.Thumbprint, second.Thumbprint);
        Assert.Contains("100.101.102.103", second.Extensions.OfType<X509SubjectAlternativeNameExtension>().Single()
            .EnumerateIPAddresses().Select(i => i.ToString()));
        Assert.Equal(caPrint, ca.Ca.Thumbprint);

        // a restart keeps both: the phone's trust and the certificate in use
        var again = new WebCa(_dir, () => addresses.ToList(), () => ["desk-pc"]);
        Assert.Equal(caPrint, again.Ca.Thumbprint);
        Assert.Equal(second.Thumbprint, again.Server(true).Thumbprint);
        Assert.True(again.Ca.HasPrivateKey);

        // near its end, it is issued again from the same CA
        var late = new WebCa(_dir, () => addresses.ToList(), () => ["desk-pc"], () => DateTimeOffset.UtcNow.AddDays(380));
        Assert.Equal(caPrint, late.Ca.Thumbprint);
        Assert.NotEqual(second.Thumbprint, late.Server(true).Thumbprint);
    }

    [Fact]
    public void TheProfileIsAValidRootCertificatePayload()
    {
        using var ca = WebCa.CreateCa("Desk PC", DateTimeOffset.UtcNow);
        var xml = WebCa.Profile(ca, "Desk <PC> & co");
        var doc = new XmlDocument { XmlResolver = null };
        doc.Load(XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore }));
        Assert.Equal("plist", doc.DocumentElement!.Name);
        static string? Value(XmlNode dict, string key)
        {
            var nodes = dict.ChildNodes.Cast<XmlNode>().ToList();
            var i = nodes.FindIndex(n => n.Name == "key" && n.InnerText == key);
            return i < 0 ? null : nodes[i + 1].Name is "string" or "data" or "integer" ? nodes[i + 1].InnerText : nodes[i + 1].Name;
        }
        var top = doc.DocumentElement!.SelectSingleNode("dict")!;
        Assert.Equal("Configuration", Value(top, "PayloadType"));
        Assert.Equal("Nookpad (Desk <PC> & co)", Value(top, "PayloadDisplayName"));
        Assert.Equal("1", Value(top, "PayloadVersion"));
        Assert.True(Guid.TryParse(Value(top, "PayloadUUID"), out _));
        var payload = top.SelectSingleNode("array/dict")!;
        Assert.Equal("com.apple.security.root", Value(payload, "PayloadType"));
        Assert.Equal(Convert.ToBase64String(ca.RawData), Value(payload, "PayloadContent"));
        Assert.NotEqual(Value(top, "PayloadUUID"), Value(payload, "PayloadUUID"));
        // the same CA gives the same profile, so a second download replaces the first
        Assert.Equal(xml, WebCa.Profile(ca, "Desk <PC> & co"));
        Assert.Matches("^([0-9A-F]{2} ){5}[0-9A-F]{2}$", WebCa.Check(ca));
        Assert.StartsWith(WebCa.Check(ca).Replace(" ", ""), WebCa.Fingerprint(ca).ToUpperInvariant());
    }
}

/// <summary>Pairing codes and browser keys for the web app.</summary>
public sealed class WebClientsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pb-webclients-" + Guid.NewGuid());
    private string File => Path.Combine(_dir, "web-clients.json");

    public WebClientsTests() => Directory.CreateDirectory(_dir);
    public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } }

    [Fact]
    public void ACodeWorksOnceAndOnlyTheKeysHashIsKept()
    {
        var clients = new WebClients(File);
        var (code, _, _) = clients.Start(1000);
        Assert.Matches("^[0-9]{6}$", code);
        var claimed = clients.Claim(code[..3] + " " + code[3..], WebClients.NameFor("iphone"), 2000);
        Assert.NotNull(claimed);
        Assert.Equal("iPhone (Safari)", claimed!.Value.Client.Name);
        Assert.Matches("^web[0-9a-f]{10}$", claimed.Value.Client.Id);
        Assert.Null(clients.Claim(code, "Browser", 2001)); // used
        Assert.Equal(1, clients.Claims);
        Assert.Equal(claimed.Value.Client.Id, clients.Find(claimed.Value.Token)?.Id);
        Assert.Null(clients.Find("nope"));
        var saved = System.IO.File.ReadAllText(File);
        Assert.DoesNotContain(claimed.Value.Token, saved);
        Assert.Contains(WebClients.Hash(claimed.Value.Token), saved);
        // kept across a restart, and removed for good
        var again = new WebClients(File);
        Assert.NotNull(again.Find(claimed.Value.Token));
        Assert.True(again.Remove(claimed.Value.Client.Id));
        Assert.Null(again.Find(claimed.Value.Token));
        Assert.Null(new WebClients(File).Find(claimed.Value.Token));
    }

    [Fact]
    public void ACodeExpires()
    {
        var clients = new WebClients(File);
        var (code, expires, _) = clients.Start(0);
        Assert.Equal(WebClients.CodeLifetimeMs, expires);
        Assert.Null(clients.Claim(code, "Browser", expires + 1));
        Assert.Null(clients.Claim(code, "Browser", 1)); // dropped once seen expired
    }

    [Fact]
    public void FiveWrongCodesEndTheCode()
    {
        var clients = new WebClients(File);
        var (code, _, _) = clients.Start(0);
        var wrong = code == "000000" ? "111111" : "000000";
        for (var i = 0; i < WebClients.MaxFailures; i++) Assert.Null(clients.Claim(wrong, "Browser", 1));
        Assert.Null(clients.Claim(code, "Browser", 2));
        // a new code from the settings page works again
        var (next, _, _) = clients.Start(3);
        Assert.NotNull(clients.Claim(next, "Browser", 4));
    }

    [Fact]
    public void ACancelledCodeStopsWorkingButANewerOneStays()
    {
        var clients = new WebClients(File);
        var (_, _, first) = clients.Start(0);
        var (code, _, _) = clients.Start(1);
        clients.Cancel(first); // a late cancel from an older dialog
        Assert.NotNull(clients.Claim(code, "Browser", 2));
        var (again, _, attempt) = clients.Start(3);
        clients.Cancel(attempt);
        Assert.Null(clients.Claim(again, "Browser", 4));
    }

    [Theory]
    [InlineData("iphone", "iPhone (Safari)")]
    [InlineData("ipad", "iPad (Safari)")]
    [InlineData("<script>", "Browser")]
    [InlineData(null, "Browser")]
    public void TheNameComesFromAFixedSet(string? kind, string name) => Assert.Equal(name, WebClients.NameFor(kind));
}

/// <summary>
/// The web app port behind the agent's real request gate, on a real TLS socket with a certificate from the web CA: what an
/// unpaired browser may fetch, pairing with a code, the cookie, the API a paired browser reaches, Origin checks, removal.
/// </summary>
public sealed class WebAppGateTests : IAsyncLifetime
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "pb-webapp-gate-" + Guid.NewGuid());
    private readonly string _config;
    private readonly ConfigStore _store;
    private WebApplication? _app;
    private WebCa? _ca;
    private WebClients? _clients;
    private HttpClient? _http;
    private int _local, _web;
    private int _stamp;

    public WebAppGateTests()
    {
        Directory.CreateDirectory(_root);
        _config = Path.Combine(_root, "config.json");
        _store = new ConfigStore(_config);
        WriteConfig(true);
    }

    private void WriteConfig(bool wifiOn)
    {
        System.IO.File.WriteAllText(_config, "{\"lan\":{\"enabled\":" + (wifiOn ? "true" : "false") + ",\"token\":\"phone-key-0123456789\",\"webhookToken\":\"hook-key-0123456789\"}}");
        System.IO.File.SetLastWriteTimeUtc(_config, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(++_stamp));
    }

    public async Task InitializeAsync()
    {
        _ca = new WebCa(_root, () => ["127.0.0.1"], () => ["localhost"]);
        _clients = new WebClients(Path.Combine(_root, "web-clients.json"));
        for (var attempt = 0; ; attempt++)
        {
            (_local, _web) = (UsbLink.FreeLoopbackPort(), UsbLink.FreeLoopbackPort());
            if (_local == _web) continue;
            try { _app = await StartAsync(); break; }
            catch (IOException) when (attempt < 5) { }
        }
        var ca = _ca.Ca;
        _http = new HttpClient(new SocketsHttpHandler
        {
            UseProxy = false,
            UseCookies = false,
            AllowAutoRedirect = false,
            // what the iPhone does once the profile is trusted: the chain must end at the web CA and name this address
            SslOptions =
            {
                RemoteCertificateValidationCallback = (_, cert, _, errors) =>
                {
                    if (cert is null || (errors & SslPolicyErrors.RemoteCertificateNameMismatch) != 0) return false;
                    using var chain = new X509Chain();
                    chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
                    chain.ChainPolicy.CustomTrustStore.Add(ca);
                    chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                    return chain.Build(new X509Certificate2(cert));
                },
            },
        }) { Timeout = TimeSpan.FromSeconds(20) };
    }

    private async Task<WebApplication> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrelHttpsConfiguration();
        builder.WebHost.ConfigureKestrel(k =>
        {
            k.Listen(IPAddress.Loopback, _local);
            k.Listen(IPAddress.Loopback, _web, l => l.UseHttps(new HttpsConnectionAdapterOptions { ServerCertificateSelector = (_, _) => _ca!.Server() }));
        });
        var app = builder.Build();
        var usb = new UsbLink(UsbLink.FreeLoopbackPort(), "pin");
        var gate = new RequestGate(_local, [$"http://127.0.0.1:{_local}"], usb, null, _store, _ => false, NullLogger.Instance,
            new WebApp(_web, _clients!, _ca!, _store, NullLogger.Instance));
        app.UseRouting();
        app.Use(gate.InvokeAsync);
        // stand-ins for the agent's endpoints: one the phone may use, and ones it may not
        app.MapGet("/api/state", (HttpRequest req) => Results.Json(new { device = req.Headers["X-Nookpad-Device"].ToString(), model = req.Headers["X-Nookpad-Model"].ToString(), app = req.Headers["X-Nookpad-App"].ToString() }));
        app.MapPost("/api/rules/pause", () => Results.Ok());
        app.MapGet("/api/settings", () => Results.Ok());
        app.MapGet("/api/stream", () => Results.Ok());
        app.MapPost("/api/bridge/clipboard", () => Results.Ok());
        app.MapGet("/", () => Results.Text("settings page"));
        await app.StartAsync();
        return app;
    }

    public async Task DisposeAsync()
    {
        _http?.Dispose();
        if (_app is not null) { await _app.StopAsync(); await _app.DisposeAsync(); }
        try { Directory.Delete(_root, true); } catch (IOException) { }
    }

    private string Url(string path) => $"https://127.0.0.1:{_web}{path}";
    private string Origin => $"https://127.0.0.1:{_web}";

    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, string? cookie = null, string? origin = null, string? body = null,
        string? fetchSite = null, (string, string)? header = null)
    {
        var m = new HttpRequestMessage(method, Url(path));
        if (cookie is not null) m.Headers.Add("Cookie", $"{WebClients.CookieName}={cookie}");
        if (origin is not null) m.Headers.Add("Origin", origin);
        if (fetchSite is not null) { m.Headers.Add("Sec-Fetch-Site", fetchSite); m.Headers.Add("Sec-Fetch-Mode", "cors"); }
        if (header is { } h) m.Headers.Add(h.Item1, h.Item2);
        if (body is not null) m.Content = new StringContent(body, Encoding.UTF8, "application/json");
        return await _http!.SendAsync(m);
    }

    private async Task<string> PairAsync()
    {
        var (code, _, _) = _clients!.Start(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        using var res = await Send(HttpMethod.Post, WebApp.PairPath, origin: Origin, body: $"{{\"code\":\"{code}\",\"kind\":\"iphone\"}}");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var set = res.Headers.GetValues("Set-Cookie").Single();
        Assert.StartsWith(WebClients.CookieName + "=", set);
        var lower = set.ToLowerInvariant();
        Assert.Contains("httponly", lower);
        Assert.Contains("secure", lower);
        Assert.Contains("samesite=strict", lower);
        Assert.Contains("path=/", lower);
        Assert.Contains("max-age=", lower);
        Assert.DoesNotContain("domain=", lower);
        return set[(WebClients.CookieName.Length + 1)..set.IndexOf(';')];
    }

    [Fact]
    public async Task WithoutAKeyOnlyThePairingFilesAreServed()
    {
        foreach (var (path, type) in new[]
        {
            ("/nookpad.mobileconfig", "application/x-apple-aspen-config"), ("/nookpad-ca.crt", "application/x-x509-ca-cert"),
            ("/nookpad-ca.cer", "application/x-x509-ca-cert"), ("/manifest.webmanifest", "application/manifest+json"),
            ("/apple-touch-icon.png", "image/png"), ("/i18n.js", "text/javascript"), ("/locale-zz-nav.js", "text/javascript"),
            ("/", "text/html"),
        })
        {
            using var res = await Send(HttpMethod.Get, path);
            Assert.True(res.StatusCode == HttpStatusCode.OK, path);
            Assert.StartsWith(type, res.Content.Headers.ContentType!.ToString());
        }
        using (var page = await Send(HttpMethod.Get, "/"))
        {
            var html = await page.Content.ReadAsStringAsync();
            Assert.Contains("w.pair.title", html); // the code screen, not the panel and not the settings page
            Assert.DoesNotContain("main.js", html);
            Assert.Equal("no-store", page.Headers.CacheControl?.ToString());
        }
        using (var crt = await Send(HttpMethod.Get, "/nookpad-ca.cer"))
            Assert.Equal(_ca!.Ca.RawData, await crt.Content.ReadAsByteArrayAsync());
        using (var icon = await Send(HttpMethod.Get, "/apple-touch-icon.png"))
        {
            var png = await icon.Content.ReadAsByteArrayAsync();
            Assert.Equal(180, System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16))); // IHDR width
            Assert.Equal(180, System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20))); // and height
        }
        foreach (var path in new[] { "/main.js", "/style.css", "/widgets/basic.js", "/api/state", "/api/settings", "/settings.html", "/index.html/../main.js" })
        {
            using var res = await Send(HttpMethod.Get, path);
            Assert.True(res.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.NotFound, $"{path}: {res.StatusCode}");
        }
        // a made-up key is no key
        using (var res = await Send(HttpMethod.Get, "/api/state", cookie: "AAAA")) Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task APairedBrowserReachesThePanelAndThePhoneApiAsItsOwnDevice()
    {
        var key = await PairAsync();
        var id = _clients!.All().Single().Id;
        using (var res = await Send(HttpMethod.Get, "/api/state", key, header: ("X-Nookpad-Device", "spoofed")))
        {
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            var body = await res.Content.ReadAsStringAsync();
            Assert.Contains($"\"device\":\"{id}\"", body);
            Assert.Contains("\"model\":\"iPhone (Safari)\"", body);
            Assert.Equal("no-store", res.Headers.CacheControl?.ToString());
        }
        // it cannot pass for the phone app (whose version picks the app updates)
        using (var res = await Send(HttpMethod.Get, "/api/state", key, header: ("X-Nookpad-App", "9.9.9")))
            Assert.Contains("\"app\":\"\"", await res.Content.ReadAsStringAsync());
        using (var page = await Send(HttpMethod.Get, "/", key))
        {
            // the Home Screen page is the landscape frame around the panel
            var html = await page.Content.ReadAsStringAsync();
            Assert.Contains("<iframe id=\"panel\" src=\"/index.html\"", html);
            Assert.Contains("apple-mobile-web-app-capable", html);
            Assert.Contains("rel=\"manifest\"", html);
            Assert.Contains(WebClients.CookieName + "=", page.Headers.GetValues("Set-Cookie").Single());
        }
        using (var page = await Send(HttpMethod.Get, "/index.html", key))
        {
            var html = await page.Content.ReadAsStringAsync();
            Assert.Contains("class=\"web-app\"", html);
            Assert.Contains("apple-mobile-web-app-capable", html);
            Assert.Contains("black-translucent", html);
            Assert.Contains("rel=\"manifest\"", html);
            Assert.Contains("main.js", html);
            Assert.Contains(WebClients.CookieName + "=", page.Headers.GetValues("Set-Cookie").Single()); // renewed
        }
        using (var js = await Send(HttpMethod.Get, "/main.js", key)) Assert.Equal(HttpStatusCode.OK, js.StatusCode);
        using (var js = await Send(HttpMethod.Get, "/widgets/basic.js", key)) Assert.Equal(HttpStatusCode.OK, js.StatusCode);
        // the settings, the phone app's bridge and its live stream stay out of reach
        foreach (var (method, path) in new[] { (HttpMethod.Get, "/api/settings"), (HttpMethod.Get, "/api/stream"), (HttpMethod.Post, "/api/bridge/clipboard") })
        {
            using var res = await Send(method, path, key, origin: Origin, body: method == HttpMethod.Post ? "{}" : null);
            Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        }
    }

    [Fact]
    public async Task OnlyThisOriginMayChangeSomething()
    {
        var key = await PairAsync();
        using (var res = await Send(HttpMethod.Post, "/api/rules/pause", key, origin: Origin, fetchSite: "same-origin")) Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        using (var res = await Send(HttpMethod.Post, "/api/rules/pause", key)) Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode); // no Origin
        using (var res = await Send(HttpMethod.Post, "/api/rules/pause", key, origin: "https://evil.example")) Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        using (var res = await Send(HttpMethod.Post, "/api/rules/pause", key, origin: "null")) Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode); // a sandboxed widget
        using (var res = await Send(HttpMethod.Get, "/api/state", key, fetchSite: "cross-site")) Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        // pairing too: a page elsewhere cannot try codes through the phone's browser
        var (code, _, _) = _clients!.Start(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        using (var res = await Send(HttpMethod.Post, WebApp.PairPath, body: $"{{\"code\":\"{code}\"}}")) Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        using (var res = await Send(HttpMethod.Post, WebApp.PairPath, origin: "https://evil.example", body: $"{{\"code\":\"{code}\"}}")) Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        Assert.Single(_clients.All());
    }

    [Fact]
    public async Task AWrongCodeOrAGarbledBodyIsRefusedPlainly()
    {
        _clients!.Start(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        foreach (var body in new[] { "{\"code\":\"12345\"}", "not json", "{\"code\":12}", "{}", "{\"code\":\"" + new string('1', 2000) + "\"}" })
        {
            using var res = await Send(HttpMethod.Post, WebApp.PairPath, origin: Origin, body: body);
            Assert.True(res.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.RequestEntityTooLarge, $"{body}: {res.StatusCode}");
            Assert.False(res.Headers.Contains("Set-Cookie"));
        }
        Assert.Empty(_clients.All());
    }

    [Fact]
    public async Task RemovingTheBrowserOrTurningWifiOffEndsItsKey()
    {
        var key = await PairAsync();
        var id = _clients!.All().Single().Id;
        Assert.True(_clients.Remove(id));
        using (var res = await Send(HttpMethod.Get, "/api/state", key)) Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        using (var res = await Send(HttpMethod.Get, "/", key)) Assert.Contains("w.pair.title", await res.Content.ReadAsStringAsync());

        var second = await PairAsync();
        WriteConfig(false);
        using (var res = await Send(HttpMethod.Get, "/api/state", second)) Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        using (var res = await Send(HttpMethod.Get, "/nookpad.mobileconfig")) Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task TheLocalPortIsUnchanged()
    {
        using var http = new HttpClient();
        Assert.Equal("settings page", await http.GetStringAsync($"http://127.0.0.1:{_local}/"));
        // the web app's files are not on the local port: it never sees a pairing request
        using var res = await http.PostAsync($"http://127.0.0.1:{_local}{WebApp.PairPath}", new StringContent("{}"));
        Assert.NotEqual(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public void ThePanelIsMarkedAsTheWebApp()
    {
        var html = WebApp.PanelHtml("<!doctype html>\n<html lang=\"en\">\n<head>\n<title>x</title>\n</head>");
        Assert.Contains("<html lang=\"en\" class=\"web-app\">", html);
        Assert.Contains("apple-mobile-web-app-status-bar-style", html);
        using var manifest = System.Text.Json.JsonDocument.Parse(WebApp.Manifest);
        Assert.Equal("standalone", manifest.RootElement.GetProperty("display").GetString());
        Assert.Equal("/", manifest.RootElement.GetProperty("start_url").GetString());
        Assert.Equal("Nookpad", manifest.RootElement.GetProperty("name").GetString());
    }

    [Fact]
    public void ThePhonesWifiPathsAreTheWebAppsWithoutTheAppsOwnChannels()
    {
        Assert.True(WebApp.Allowed("GET", "/api/state"));
        Assert.True(WebApp.Allowed("GET", "/api/config"));
        Assert.True(WebApp.Allowed("GET", "/api/trackpad"));
        Assert.False(WebApp.Allowed("GET", "/api/settings"));
        Assert.False(WebApp.Allowed("POST", "/api/pair/claim"));
        Assert.False(WebApp.Allowed("POST", "/api/bridge/clipboard"));
        Assert.False(WebApp.Allowed("GET", "/api/stream"));
        Assert.False(WebApp.Allowed("POST", "/api/webapp/start"));
        Assert.False(WebApp.Allowed("DELETE", "/api/webapp/clients/web1"));
    }
}
