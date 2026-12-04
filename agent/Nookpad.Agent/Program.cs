using System.Net;
using System.Net.Security;
using System.Text.Json;
using Nookpad.Agent;
using Microsoft.AspNetCore.Server.Kestrel.Https;

// Nookpad agent. Two listeners:
//  - http://127.0.0.1:<LocalPort>: the settings page (pairing QR code) and the same API, for this computer only.
//  - https://<any>:<LanPort>: the phones over Wi-Fi, with the pinned certificate and the phone key on every request
//    (the exchange the Nookpad phone apps expect).

if (args.SkipWhile(a => a != "--config").Skip(1).FirstOrDefault() is { Length: > 0 } dir) AppPaths.ConfigDir = dir;
var cfg = Config.Load();
var cert = Lan.Certificate();
var fingerprint = Lan.Fingerprint(cert);
var codes = new PairingCodes();
var selfSigned = SslStreamCertificateContext.Create(cert, additionalCertificates: null);
var tailscale = new TailscaleCert();

var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = AppContext.BaseDirectory });
builder.Logging.SetMinimumLevel(LogLevel.Warning).AddFilter("Nookpad", LogLevel.Information);
builder.WebHost.ConfigureKestrel(k =>
{
    k.AddServerHeader = false;
    k.Limits.MaxRequestBodySize = 64 * 1024;
    k.Listen(IPAddress.Loopback, cfg.LocalPort);
    // a browser that asks for this computer's Tailscale name gets the real Tailscale certificate; everything else (the
    // phone apps connect by address) gets the pinned self-signed one
    k.Listen(IPAddress.Any, cfg.LanPort, o => o.UseHttps(new TlsHandshakeCallbackOptions
    {
        OnConnection = c => ValueTask.FromResult(new SslServerAuthenticationOptions
        {
            ServerCertificateContext = tailscale.For(c.ClientHelloInfo.ServerName) ?? selfSigned,
        }),
    }));
});
builder.Services.AddHostedService(_ => tailscale);
builder.Services.AddSingleton<SystemStats>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<SystemStats>());
// the computer on the network for PIN pairing (Bonjour)
builder.Services.AddHostedService(sp => new Bonjour(fingerprint, cfg.LanPort, sp.GetRequiredService<ILoggerFactory>().CreateLogger("Nookpad")));
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase);

var app = builder.Build();
var log = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Nookpad");
tailscale.Log = log;
var stats = app.Services.GetRequiredService<SystemStats>();
var media = Media.Create();
var windows = WindowMover.Create();
var claude = new ClaudeUsage(log);
const string NoWindows = "Windows by monitor works on macOS and Windows";
long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
bool IsLocal(HttpContext c) => c.Connection.LocalPort == cfg.LocalPort;
var devices = new Devices();

// ---------------------------------------------------------------- the gate in front of every request
// the panel calls /agent/api/…: the apps forward that to /api, and in a phone's browser it arrives as it is
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/agent/api", out var rest)) ctx.Request.Path = "/api" + rest;
    await next();
});
app.Use(async (ctx, next) =>
{
    var path = ctx.Request.Path;
    if (IsLocal(ctx))
    {
        // a web page in a browser on this computer must not drive the agent: only the settings page's own origin
        if (ctx.Request.Headers.Origin is { Count: > 0 } origin && origin.ToString() != $"http://127.0.0.1:{cfg.LocalPort}" && origin.ToString() != $"http://localhost:{cfg.LocalPort}")
        { ctx.Response.StatusCode = 403; return; }
        await next();
        return;
    }
    // Wi-Fi: the phone apps never send Origin; the panel in a phone's browser sends its own (https://<this computer>:<LanPort>).
    // Any other web page is refused.
    if (ctx.Request.Headers.Origin is { Count: > 0 } lanOrigin && lanOrigin.ToString() != $"https://{ctx.Request.Host}") { ctx.Response.StatusCode = 403; return; }
    // the panel itself, its icons, and what a browser needs to pair: no key (the API behind it needs one)
    if (HttpMethods.IsGet(ctx.Request.Method) || HttpMethods.IsHead(ctx.Request.Method))
    {
        if (path == "/") { ctx.Response.Redirect("/app/"); return; }
        if (path.StartsWithSegments("/app") || path == "/api/pair/hello")
        {
            ctx.Response.Headers.XFrameOptions = "DENY";
            ctx.Response.Headers.ContentSecurityPolicy = "default-src 'self'; img-src 'self' blob: data:; style-src 'self' 'unsafe-inline'; frame-ancestors 'none'";
            ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
            await next();
            return;
        }
    }
    if (path == "/api/pair/claim" && HttpMethods.IsPost(ctx.Request.Method))
    {
        ctx.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>()!.MaxRequestBodySize = 1024;
        await next();
        return;
    }
    if (path.StartsWithSegments("/api/pair") || path.StartsWithSegments("/api/login-item") || path == "/" || path.StartsWithSegments("/settings")
        || path.StartsWithSegments("/layout") || ((path.StartsWithSegments("/api/profiles") || path.StartsWithSegments("/api/templates")) && !HttpMethods.IsGet(ctx.Request.Method)) || path.StartsWithSegments("/api/hook") || path.StartsWithSegments("/api/notify") || path.StartsWithSegments("/api/approvals/request") || (path.StartsWithSegments("/api/panel-layout") && !HttpMethods.IsGet(ctx.Request.Method)))
    { ctx.Response.StatusCode = 404; return; }
    if (!Lan.Authorized(ctx.Request.Headers.Authorization, cfg.Token)) { ctx.Response.StatusCode = 403; return; }
    // the dashboard's list of devices: who used the panel, and who is on it now (a stream counts while it is open)
    var device = devices.Seen(ctx.Request, ctx.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "");
    if (path == "/api/stream")
    {
        devices.StreamOpened(device);
        try { await next(); } finally { devices.StreamClosed(device); }
        return;
    }
    await next();
});

// ---------------------------------------------------------------- panel preview (development, this computer only)
// With NOOKPAD_PANEL_DIR set to android/app/src/main/assets/www, the panel opens at http://127.0.0.1:<LocalPort>/panel/
// in a browser, and its /agent/api/… requests reach the API as the phone app forwards them.
if (Environment.GetEnvironmentVariable("NOOKPAD_PANEL_DIR") is { Length: > 0 } panelDir && Directory.Exists(panelDir))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(Path.GetFullPath(panelDir)),
        RequestPath = "/panel",
        OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "no-store",
    });
    app.MapGet("/panel", () => Results.Redirect("/panel/index.html"));
}
// ---------------------------------------------------------------- the panel for a phone's browser: https://<computer>:<LanPort>/app/
var appDir = Environment.GetEnvironmentVariable("NOOKPAD_PANEL_DIR") is { Length: > 0 } devPanel && Directory.Exists(devPanel)
    ? Path.GetFullPath(devPanel) : Path.Combine(AppContext.BaseDirectory, "panel");
if (Directory.Exists(appDir))
{
    var appFiles = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(appDir);
    var types = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
    types.Mappings[".webmanifest"] = "application/manifest+json";
    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = appFiles, RequestPath = "/app" });
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = appFiles, RequestPath = "/app", ContentTypeProvider = types,
        OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "no-cache",
    });
}

// routes are matched here, after the path rewrite above
app.UseRouting();
app.MapGet("/app", () => Results.Redirect("/app/"));

// ---------------------------------------------------------------- settings page and pairing (this computer only)
// the first page: pairing until a phone has used the panel, then the dashboard (Rupa panel and the devices)
IResult Page(string file) => Results.File(Path.Combine(AppContext.BaseDirectory, "wwwroot", file), "text/html; charset=utf-8");
app.MapGet("/", () => Page(devices.Any() ? "layout.html" : "settings.html"));
app.MapGet("/settings", () => Page("settings.html"));
app.MapGet("/api/pair/devices", () => Results.Json(new { devices = devices.List() }));
app.MapPost("/api/pair/devices/remove", (string id) => { devices.Remove(id); return Results.Json(new { devices = devices.List() }); });
app.MapPost("/api/pair/start", () =>
{
    var (code, expiresAt) = codes.Start(Now());
    var hosts = Lan.Addresses();
    var link = PairingCodes.Link(Environment.MachineName, fingerprint, cfg.LanPort, hosts, code);
    return Results.Json(new { pc = Environment.MachineName, hosts, port = cfg.LanPort, expiresAt, claims = codes.Claims,
        check = PairingCodes.Check(fingerprint), link, qr = PairingCodes.Svg(link) });
});
app.MapPost("/api/pair/cancel", () => { codes.Cancel(); codes.CancelPin(); return Results.Ok(); });
app.MapPost("/api/pair/pin", () =>
{
    var (pin, expiresAt) = codes.StartPin(Now());
    return Results.Json(new { pin, expiresAt, claims = codes.Claims, check = PairingCodes.Check(fingerprint), pc = Environment.MachineName });
});
// what a phone's browser shows before it pairs: which computer, and the certificate the proof is made over
app.MapGet("/api/pair/hello", () => Results.Json(new { pc = Environment.MachineName, fingerprint, check = PairingCodes.Check(fingerprint) }));
// the address a phone opens in its browser, and its QR code (settings page)
// the Tailscale name comes first when its certificate is ready: the browser trusts it, with no warning
object WebInfo()
{
    var ts = tailscale.Now;
    var secure = ts.State == TailscaleCert.State.Ready ? $"https://{ts.Name}:{cfg.LanPort}/" : null;
    var urls = Lan.Addresses().Select(h => $"https://{h}:{cfg.LanPort}/").ToArray();
    var first = secure ?? urls.FirstOrDefault();
    return new
    {
        secure, urls, qr = first is null ? null : PairingCodes.Svg(first),
        // for a phone without Tailscale: the Wi-Fi address (the browser warns about the certificate once)
        wifiQr = urls.Length > 0 ? PairingCodes.Svg(urls[0]) : null,
        tailscale = new { state = ts.State.ToString().ToLowerInvariant(), name = ts.Name, expires = ts.Expires?.ToUnixTimeMilliseconds() },
    };
}
app.MapGet("/api/pair/web", () => Results.Json(WebInfo()));
// "Semak semula" on the settings page, after switching HTTPS on in the Tailscale admin console
app.MapPost("/api/pair/tailscale", async () => { await tailscale.RefreshAsync(); return Results.Json(WebInfo()); });
app.MapGet("/api/pair/status", () => Results.Json(new { claims = codes.Claims, check = PairingCodes.Check(fingerprint), hosts = Lan.Addresses(), port = cfg.LanPort }));
app.MapPost("/api/pair/forget", () =>
{
    cfg.Token = Config.NewToken();
    cfg.Save();
    devices.Clear();
    log.LogInformation("pairing: every phone forgotten (new phone key)");
    return Results.Ok(new { ok = true });
});

// The Android app on a phone plugged in over USB (settings page; under /api/pair, so this computer only)
var showEmulators = Environment.GetEnvironmentVariable("NOOKPAD_EMULATORS") == "1";
app.MapGet("/api/pair/usb", async () =>
{
    var adb = PhoneInstall.Adb();
    var phones = adb is null ? [] : await Task.Run(() => PhoneInstall.Phones(adb, showEmulators));
    return Results.Json(new { adb = adb is not null, apk = PhoneInstall.Apk() is not null, phones });
});
app.MapPost("/api/pair/usb/install", async (string serial) =>
{
    if (PhoneInstall.Adb() is not { } adb) return Results.Json(new PhoneInstall.Result(false, "adb tak dijumpai di komputer ni."));
    if (PhoneInstall.Apk() is not { } apk) return Results.Json(new PhoneInstall.Result(false, "Fail APK tiada. Jalankan setup sekali lagi untuk bina app Android."));
    var result = await Task.Run(() => PhoneInstall.Install(adb, apk, serial));
    log.LogInformation("USB install on {Serial}: {Message}", serial, result.Ok ? "installed" : result.Message);
    return Results.Json(result);
});

// "Start at Login" (settings page; the same entry setup.sh / setup.ps1 write)
object LoginState() => new { supported = LoginItem.Supported, enabled = LoginItem.Enabled, target = LoginItem.Target(),
    running = LoginItem.RunningPath, installed = LoginItem.RunningInstalled };
app.MapGet("/api/login-item", () => Results.Json(LoginState()));
app.MapPost("/api/login-item", (bool on) =>
{
    var error = LoginItem.Set(on);
    if (error is null) log.LogInformation("start at login: {State}", on ? "on" : "off");
    return Results.Json(new { ok = error is null, error, state = LoginState() });
});

// the phone trades the one-time code for the phone key (phone app contract: fingerprint and token are required)
app.MapPost("/api/pair/claim", async (HttpRequest req) =>
{
    PairClaim? claim = null;
    try { claim = await req.ReadFromJsonAsync<PairClaim>(); }
    catch (Exception e) when (e is JsonException or BadHttpRequestException or IOException or InvalidOperationException) { }
    // a QR code's one-time code, or a PIN's proof (HMAC of the PIN over the fingerprint the phone pinned)
    var ok = claim?.Code is { Length: > 0 and <= 64 } code ? codes.Claim(code, Now())
        : claim?.Proof is { Length: 64 } proof && codes.ClaimPin(proof, fingerprint, Now());
    if (!ok)
    {
        log.LogInformation("pairing: a code or PIN was refused");
        return Results.StatusCode(403);
    }
    log.LogInformation("pairing: a phone paired ({Model})", req.Headers["X-Nookpad-Model"].ToString());
    return Results.Json(new { enabled = true, pc = Environment.MachineName, fingerprint, token = cfg.Token, port = cfg.LanPort, hosts = Lan.Addresses() });
});

// ---------------------------------------------------------------- the panel's data
object State() => new { name = Environment.MachineName, pc = stats.Current, media = media.Current, at = Now() };
app.MapGet("/api/state", () => Results.Json(State()));

// Android keeps this open while the panel is in front; it drops a stream that is silent for 8 s, so a state goes every second
app.MapGet("/api/stream", async (HttpContext ctx, CancellationToken ct) =>
{
    ctx.Response.Headers.ContentType = "text/event-stream";
    ctx.Response.Headers.CacheControl = "no-store";
    var id = 0;
    try
    {
        while (!ct.IsCancellationRequested)
        {
            await ctx.Response.WriteAsync($"id: {++id}\nevent: state\ndata: {JsonSerializer.Serialize(State(), JsonSerializerOptions.Web)}\n\n", ct);
            await ctx.Response.Body.FlushAsync(ct);
            await Task.Delay(1000, ct);
        }
    }
    catch (OperationCanceledException) { }
    catch (IOException) { }
});

// cover art: a plain GET (the phone apps let image requests through only on /api/art)
app.MapGet("/api/art", (string? k) => k is not null && media.Art(k) is { } art
    ? Results.File(art.Data, art.Type, lastModified: null, entityTag: null, enableRangeProcessing: false) : Results.NotFound());

// Android sends no request body on a panel POST: every argument is in the query string
app.MapPost("/api/media/{action}", async (string action) =>
    Media.Actions.Contains(action) && await media.Command(action) ? Results.Json(new { ok = true }) : Results.Json(new { ok = false, error = "Nothing is playing" }));

// ---------------------------------------------------------------- the panel's pages and look
// phones read it (with ?have= the version they hold: then only the version comes back while nothing changed);
// only the settings page on this computer changes it
var panelLayout = PanelLayouts.Load();
var profiles = new ProfileStore();
profiles.Ensure(panelLayout);
object LayoutAnswer(string? have)
{
    var v = PanelLayouts.Version(panelLayout);
    return have == v ? new { v } : new { v, layout = panelLayout };
}
app.MapGet("/layout", () => Page("layout.html"));
app.MapGet("/api/panel-layout", (string? have) => Results.Json(LayoutAnswer(have)));
app.MapPost("/api/panel-layout", async (HttpRequest req) =>
{
    PanelLayout? sent;
    try { sent = await req.ReadFromJsonAsync<PanelLayout>(); }
    catch (System.Text.Json.JsonException) { return Results.BadRequest(new { error = "Bad layout" }); }
    panelLayout = PanelLayouts.Save(sent);
    profiles.Sync(panelLayout);
    return Results.Json(LayoutAnswer(null));
});
app.MapPost("/api/panel-layout/reset", () => { PanelLayouts.Reset(); panelLayout = PanelLayouts.Default(); profiles.Sync(panelLayout); return Results.Json(LayoutAnswer(null)); });

// profiles: several whole setups for this computer; only the dashboard on this computer changes them
void LoadLayout(PanelLayout next) { panelLayout = PanelLayouts.Save(next); profiles.Sync(panelLayout); }
// once: a panel that has no shortcuts yet gets the starter keys (anything already set is left alone)
var seeded = Path.Combine(AppPaths.ConfigDir, "shortcuts-seeded");
if (!File.Exists(seeded))
{
    if (panelLayout.Settings?.Shortcuts is not { Count: > 0 })
        LoadLayout(panelLayout with { Settings = (panelLayout.Settings ?? new()) with { Shortcuts = Templates.StarterShortcuts() } });
    try { File.WriteAllText(seeded, "1"); } catch (IOException) { }
}
app.MapGet("/api/profiles", () => Results.Json(profiles.List()));
app.MapPost("/api/profiles/create", (string name, bool? blank) =>
{
    var id = profiles.Create(name, panelLayout, blank == true);
    if (id is null) return Results.Json(new { ok = false, error = "Give it a name (at most 12 profiles)" });
    if (blank == true) LoadLayout(profiles.Use(id, panelLayout)!);
    return Results.Json(new { ok = true, profiles = profiles.List() });
});
app.MapPost("/api/profiles/use", (string id) =>
{
    if (profiles.Use(id, panelLayout) is not { } next) return Results.Json(new { ok = false, error = "No such profile" });
    LoadLayout(next);
    return Results.Json(new { ok = true, profiles = profiles.List() });
});
app.MapGet("/api/templates", () => Results.Json(Templates.Catalog()));
// a setup becomes a new profile (the current one stays as it was) that keeps this person's look, language, place and calendars
app.MapPost("/api/templates/apply", (string id, string? name) =>
{
    var next = Templates.ApplySetup(id, panelLayout);
    if (next is null) return Results.Json(new { ok = false, error = "No such template" });
    var label = string.IsNullOrWhiteSpace(name) ? Templates.Catalog().Setups.First(t => t.Id == id).Name : name;
    if (profiles.CreateFrom(label, next, panelLayout) is null) return Results.Json(new { ok = false, error = "Give it a name (at most 12 profiles)" });
    LoadLayout(next);
    return Results.Json(new { ok = true, profiles = profiles.List() });
});
// a page template is added to the end of the profile in use
app.MapPost("/api/templates/add-page", (string id) =>
{
    var (next, dropped) = Templates.AddPage(id, panelLayout);
    if (next is null) return Results.Json(new { ok = false, error = "No such template (or 8 pages already)" });
    LoadLayout(next);
    return Results.Json(new { ok = true, dropped });
});
app.MapPost("/api/profiles/rename", (string id, string name) => Results.Json(new { ok = profiles.Rename(id, name), profiles = profiles.List() }));
app.MapPost("/api/profiles/delete", (string id) =>
{
    var (ok, now) = profiles.Delete(id);
    if (now is not null) LoadLayout(now);
    return Results.Json(new { ok, error = ok ? null : "The last profile cannot be deleted", profiles = profiles.List() });
});

// ---------------------------------------------------------------- AI usage (Claude for now)
var calendarFeed = new CalendarFeed();
// the events of a window (this month and the next five weeks by default) from the calendars set in the dashboard
app.MapGet("/api/calendar", async (DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct) =>
{
    var now = DateTimeOffset.Now; var first = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, now.Offset);
    var cals = panelLayout.Settings?.Calendars ?? [];
    return Results.Json(await calendarFeed.Get(cals, from ?? first.AddDays(-7), to ?? now.AddDays(35), ct));
});
// ---------------------------------------------------------------- processes, volume, batteries, on air, shortcuts
var tools = new ComputerTools();
app.MapGet("/api/processes", () => Results.Json(tools.Processes()));
app.MapPost("/api/processes/end", async (int pid, bool? force) =>
{
    var error = await Task.Run(() => tools.End(pid, force == true));
    return error is null ? Results.Json(new { ok = true }) : Results.Json(new { ok = false, error });
});
app.MapGet("/api/volume", () => Results.Json(tools.Volume()));
app.MapPost("/api/volume/set", async (int? level, bool? muted) =>
    await Task.Run(() => tools.SetVolume(level, muted)) ? Results.Json(tools.Volume()) : Results.Json(new { ok = false, error = "Could not change the volume" }));
app.MapGet("/api/mic", () => Results.Json(tools.Mic()));
app.MapPost("/api/mic/set", async (bool muted) =>
    await Task.Run(() => tools.SetMic(muted)) ? Results.Json(tools.Mic()) : Results.Json(new { ok = false, error = "Could not change the sound" }));
app.MapGet("/api/batteries", async () => Results.Json(new { supported = ComputerTools.Supported, items = await Task.Run(tools.Batteries) }));
app.MapGet("/api/onair", async () => Results.Json(await Task.Run(tools.OnAir)));
app.MapGet("/api/frontmost", async () => Results.Json(new { app = await Task.Run(tools.Frontmost) }));
// a phone names a saved shortcut by its place in the list: it can never send a command of its own
app.MapPost("/api/shortcuts/run", async (int index) =>
{
    var list = panelLayout.Settings?.Shortcuts ?? [];
    if (index < 0 || index >= list.Count) return Results.Json(new { ok = false, error = "Unknown shortcut" });
    var error = await tools.Run(list[index], media);
    return error is null ? Results.Json(new { ok = true }) : Results.Json(new { ok = false, error });
});
// rules, automation pushes and the permission prompts a Claude Code hook sends to the phone
var rules = new RuleEngine { CalendarsOf = () => panelLayout.Settings?.Calendars ?? [] };
async Task RunShortcut(int index)
{
    var list = panelLayout.Settings?.Shortcuts ?? [];
    if (index >= 0 && index < list.Count) await tools.Run(list[index], media);
}
_ = Task.Run(() => rules.Run(() => panelLayout.Settings, tools, media, stats, calendarFeed, RunShortcut, app.Lifetime.ApplicationStopping));
app.MapGet("/api/live", () => Results.Json(rules.Live()));
app.MapGet("/api/pushed", () => Results.Json(rules.Pushed()));
// scripts on this computer only (never on the Wi-Fi port): a value for rules to read, and a notice for the phones
app.MapPost("/api/hook", (string name, string value) => { rules.Push(name, value); return Results.Json(new { ok = true }); });
app.MapPost("/api/notify", (string text) => { rules.Notify(text); return Results.Json(new { ok = true }); });
app.MapPost("/api/approvals/request", async (HttpRequest req, bool? hook, CancellationToken ct) =>
{
    ApprovalAsk? ask;
    try { ask = await req.ReadFromJsonAsync<ApprovalAsk>(ct); } catch (System.Text.Json.JsonException) { return Results.BadRequest(); }
    var tool = ask?.Tool ?? ask?.ToolName ?? "Tool";
    var summary = ask?.Summary ?? (ask?.ToolInput is { ValueKind: not System.Text.Json.JsonValueKind.Undefined and not System.Text.Json.JsonValueKind.Null } input ? input.ToString() : "");
    var decision = await rules.Ask(tool, summary, ask?.Seconds ?? 55, ct);
    if (hook != true) return Results.Json(new { decision = decision is null ? "none" : decision == true ? "allow" : "deny" });
    // what a Claude Code PermissionRequest hook prints: nothing decided means Claude Code asks on the computer as usual
    return decision is null ? Results.Json(new { })
        : Results.Json(new { hookSpecificOutput = new { hookEventName = "PermissionRequest", decision = decision == true ? (object)new { behavior = "allow" } : new { behavior = "deny", message = "Denied from the Nookpad panel" } } });
});
app.MapPost("/api/approvals/answer", (string id, bool allow) => Results.Json(new { ok = rules.Answer(id, allow) }));
app.MapPost("/api/deck/{action}", async (string action) =>
{
    var error = await Task.Run(() => tools.Deck(action));
    return error is null ? Results.Json(new { ok = true }) : Results.Json(new { ok = false, error });
});
// the Phone bridge: the Android app sends text for the clipboard and its notifications; each is off until chosen in the dashboard
app.MapGet("/api/config", () => Results.Json(new { config = new { bridge = new { notifications = panelLayout.Settings?.Bridge?.Notifications == true } } }));
app.MapPost("/api/bridge/clipboard", async (HttpRequest req) =>
{
    if (panelLayout.Settings?.Bridge?.Clipboard != true) return Results.Json(new { error = "off" }, statusCode: 403);
    if (!OperatingSystem.IsMacOS()) return Results.Json(new { error = "not supported on this system" }, statusCode: 501);
    req.HttpContext.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>()!.MaxRequestBodySize = 400_000;
    BridgeText? body;
    try { body = await req.ReadFromJsonAsync<BridgeText>(); } catch (Exception e) when (e is System.Text.Json.JsonException or BadHttpRequestException) { return Results.Json(new { error = "bad body" }, statusCode: 400); }
    if (string.IsNullOrEmpty(body?.Text)) return Results.Json(new { error = "nothing to copy" }, statusCode: 400);
    if (body.Text.Length > Bridge.MaxClipboard) return Results.Json(new { error = "too large" }, statusCode: 413);
    return await Task.Run(() => Bridge.SetClipboard(body.Text)) ? Results.Json(new { ok = true }) : Results.Json(new { error = "failed" }, statusCode: 500);
});
app.MapPost("/api/bridge/notification", async (HttpRequest req) =>
{
    if (panelLayout.Settings?.Bridge?.Notifications != true) return Results.Json(new { error = "off" }, statusCode: 403);
    if (!OperatingSystem.IsMacOS()) return Results.Json(new { error = "not supported on this system" }, statusCode: 501);
    req.HttpContext.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>()!.MaxRequestBodySize = 65_536;
    BridgeNotice? n;
    try { n = await req.ReadFromJsonAsync<BridgeNotice>(); } catch (Exception e) when (e is System.Text.Json.JsonException or BadHttpRequestException) { return Results.Json(new { error = "bad body" }, statusCode: 413); }
    if (n is null) return Results.Json(new { error = "bad body" }, statusCode: 400);
    return await Task.Run(() => Bridge.ShowNotification(n.App ?? "", n.Title ?? "", n.Text ?? "")) ? Results.Json(new { ok = true }) : Results.Json(new { error = "failed" }, statusCode: 500);
});
// the phone's own listener for copies made on this computer is not supported yet
app.MapGet("/api/bridge/stream", () => Results.Json(new { error = "not supported on this system" }, statusCode: 501));
// Dictation: the phone sends what it heard, and it is typed into the app in front. Only while a Dictation widget is on a page.
app.MapPost("/api/type", async (string text) =>
{
    if (!(panelLayout.Pages.Any(p => p.Widgets.Any(w => w.Type == "dictation")))) return Results.Json(new { ok = false, error = "Add the Dictation widget first" });
    var error = await Keys.Type(text ?? "");
    return error is null ? Results.Json(new { ok = true }) : Results.Json(new { ok = false, error });
});
app.MapGet("/api/ai", async (CancellationToken ct) =>
{
    return Results.Json(new { claude = await claude.Get(ct) });
});

// ---------------------------------------------------------------- windows by monitor, browser tabs
app.MapGet("/api/windows", () => Results.Json(windows?.List() ?? new DeskWindows(false, NoWindows, [], [])));
app.MapPost("/api/windows/move", async (string id, string display) =>
{
    var error = windows is null ? NoWindows : await Task.Run(() => windows.Move(id, display));
    if (error is not null) log.LogInformation("windows: moving {Id} to {Display}: {Error}", id, display, error);
    return Results.Json(new { ok = error is null, error });
});
app.MapPost("/api/windows/raise", async (string id) =>
{
    var error = windows is null ? NoWindows : await Task.Run(() => windows.Raise(id));
    if (error is not null) log.LogInformation("windows: bringing {Id} forward: {Error}", id, error);
    return Results.Json(new { ok = error is null, error });
});
app.MapPost("/api/windows/close", async (string id) =>
{
    var error = windows is null ? NoWindows : await Task.Run(() => windows.Close(id));
    if (error is not null) log.LogInformation("windows: closing {Id}: {Error}", id, error);
    return Results.Json(new { ok = error is null, error });
});
app.MapPost("/api/windows/quit", async (string id, bool? force) =>
{
    var r = windows is null ? new QuitResult(NoWindows, false, null) : await Task.Run(() => windows.Quit(id, force == true));
    log.LogInformation("windows: quitting the app of {Id} (force {Force}): {Result}", id, force == true, r.Error ?? (r.Running ? "still running" : "quit"));
    return Results.Json(new { ok = r.Error is null, error = r.Error, running = r.Running, app = r.App });
});
app.MapPost("/api/browser-tabs/close", async (string browser, string window, string tab) =>
{
    var error = windows is null ? NoWindows : await Task.Run(() => windows.CloseTab(browser, window, tab));
    return Results.Json(new { ok = error is null, error });
});
app.MapGet("/api/browser-tabs", async () => Results.Json(windows is null ? new BrowserTabs(false, NoWindows, []) : await Task.Run(windows.AllTabs)));
app.MapPost("/api/browser-tabs/activate", async (string browser, string window, string tab) =>
{
    var error = windows is null ? NoWindows : await Task.Run(() => windows.ActivateTab(browser, window, tab));
    return Results.Json(new { ok = error is null, error });
});

Console.WriteLine($"Nookpad agent: settings at http://127.0.0.1:{cfg.LocalPort}  ·  phones on port {cfg.LanPort}  ·  check code {PairingCodes.Check(fingerprint)}");
app.Run();

public sealed record ApprovalAsk(string? Tool, string? Summary, int? Seconds,
    [property: System.Text.Json.Serialization.JsonPropertyName("tool_name")] string? ToolName = null,
    [property: System.Text.Json.Serialization.JsonPropertyName("tool_input")] System.Text.Json.JsonElement? ToolInput = null);
public sealed record BridgeText(string? Text);
public sealed record BridgeNotice(string? App, string? Title, string? Text);
