using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;

namespace Nookpad.Agent;

/// <summary>
/// The panel as a web app for an iPhone or iPad in Safari, with no app to install: a port of its own beside the Wi-Fi
/// port (only while Wi-Fi &amp; Tailscale is on), over TLS from the computer's own CA (<see cref="WebCa"/>), which the
/// phone trusts once through a profile. Without a key the port serves only what pairing needs: the profile and the CA,
/// the code screen with its strings, the manifest and the icon. A browser that typed a code (<see cref="WebClients"/>)
/// holds a key in an HttpOnly cookie and reaches the panel and the same API a phone reaches over Wi-Fi, under its own
/// device id, so Settings › Phones gives it pages and a home page like any phone.
/// </summary>
internal sealed class WebApp(int port, WebClients clients, WebCa ca, ConfigStore config, ILogger log)
{
    public int Port => port;

    /// <summary>Paths anyone on the network may GET: what a phone needs before it is paired, nothing else.</summary>
    internal static readonly string[] PublicFiles =
    [
        "/nookpad.mobileconfig", "/nookpad-ca.crt", "/nookpad-ca.cer", "/manifest.webmanifest",
        "/apple-touch-icon.png", "/apple-touch-icon-precomposed.png",
        // the code screen's strings (and the dictionary code that reads them); the panel's own files need the key
        "/i18n.js", "/locale-zz-nav.js",
    ];

    public const string PairPath = "/api/web/pair";
    /// <summary>A long life, renewed each time the web app opens (browsers cap a cookie's life at about 400 days).</summary>
    private const int CookieDays = 400;

    /// <summary>
    /// The API a paired browser may use: a phone's over Wi-Fi, without the phone app's own channels (the bridge, the live
    /// stream the Android shell keeps open, which a removed key could not end) and without the app's pairing claim.
    /// </summary>
    internal static bool Allowed(string method, PathString path) =>
        Lan.AllowedOverLan(path) && !RequestGate.IsBridgePath(path) && !Lan.IsPairingClaim(method, path)
        && path != "/api/pair/claim" && !path.StartsWithSegments("/api/stream");

    /// <summary>
    /// Answers the request itself (true), or lets it go on to the API endpoints (false) once it is a paired browser's,
    /// carrying that browser's device id.
    /// </summary>
    public async Task<bool> HandleAsync(HttpContext ctx)
    {
        var req = ctx.Request;
        var res = ctx.Response;
        res.Headers.CacheControl = "no-store";
        res.Headers["X-Content-Type-Options"] = "nosniff";
        res.Headers["Referrer-Policy"] = "no-referrer";
        res.Headers["X-Frame-Options"] = "SAMEORIGIN";
        // Wi-Fi turned off in Settings: refused at once, though the port itself closes only with a restart
        if (!config.Get().Lan.Enabled) { res.StatusCode = StatusCodes.Status403Forbidden; return true; }
        // No other site may use the browser's key: a request from a page must come from this origin (a fetch that changes
        // something always says where from), and Fetch Metadata keeps out what other sites embed or link to.
        var origin = req.Headers.Origin.ToString();
        var safe = HttpMethods.IsGet(req.Method);
        if ((origin != "" && origin != "https://" + req.Host.Value) || (!safe && origin == "")
            || BrowserGuard.IsForeign(req.Headers["Sec-Fetch-Site"], req.Headers["Sec-Fetch-Mode"], req.Method, req.Path))
        {
            res.StatusCode = StatusCodes.Status403Forbidden;
            return true;
        }
        var path = req.Path.Value ?? "/";
        if (HttpMethods.IsPost(req.Method) && path == PairPath) { await ClaimAsync(ctx); return true; }
        var client = clients.Find(req.Cookies[WebClients.CookieName]);
        if (safe && (path == "/" || path == "/index.html"))
        {
            if (client is null) await Resource(res, "webapp-pair.html", "text/html; charset=utf-8");
            else
            {
                SetCookie(res, req.Cookies[WebClients.CookieName]!); // a web app in daily use keeps its key
                // "/" is the landscape frame (webapp-shell.html), which shows the panel from /index.html
                if (path == "/") await Shell(res);
                else await Panel(res);
            }
            return true;
        }
        if (safe && PublicFiles.Contains(path)) { await Public(ctx, path); return true; }
        if (client is null) { res.StatusCode = StatusCodes.Status401Unauthorized; return true; }
        if (!req.Path.StartsWithSegments("/api"))
        {
            // the panel's own files (main.js, style.css, widgets/…), the same ones /panel/ serves on this computer
            var file = path.TrimStart('/');
            if (safe && System.Text.RegularExpressions.Regex.IsMatch(file, @"^(widgets/)?[A-Za-z0-9_.-]+$") && !file.Contains("..")
                && AppPaths.Resource("www/" + file) is { } s)
            {
                await using (s) await Send(res, s, ContentType(file));
                return true;
            }
            res.StatusCode = StatusCodes.Status404NotFound;
            return true;
        }
        if (!Allowed(req.Method, req.Path)) { res.StatusCode = StatusCodes.Status403Forbidden; return true; }
        // The browser is the device its key names, whatever it sends; and it is not the phone app, so nothing it sends
        // may pass for the app's version or platform (those pick the app updates).
        foreach (var h in new[] { "X-Nookpad-App", "X-Nookpad-Platform", "X-Nookpad-WebView", "Authorization" }) req.Headers.Remove(h);
        req.Headers["X-Nookpad-Device"] = client.Id;
        req.Headers["X-Nookpad-Model"] = client.Name;
        // the panel is on screen (it polls only while it is visible): permission prompts may wait for it like for the app
        Interlocked.Exchange(ref ApprovalStore.PhoneLastSeen, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        return false;
    }

    private async Task ClaimAsync(HttpContext ctx)
    {
        var req = ctx.Request;
        var res = ctx.Response;
        if (ctx.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit) limit.MaxRequestBodySize = 1024;
        if (req.ContentLength is > 1024) { res.StatusCode = StatusCodes.Status413PayloadTooLarge; return; }
        PairBody? body = null;
        try { body = await req.ReadFromJsonAsync<PairBody>(); }
        catch (Exception e) when (e is JsonException or BadHttpRequestException or IOException or InvalidOperationException) { }
        // checked again once the body is in: a claim that waited while Wi-Fi was turned off does not use up the code
        if (!config.Get().Lan.Enabled) { res.StatusCode = StatusCodes.Status403Forbidden; return; }
        var claimed = clients.Claim(body?.Code, WebClients.NameFor(body?.Kind), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        if (claimed is not { } ok)
        {
            res.StatusCode = StatusCodes.Status403Forbidden;
            await res.WriteAsJsonAsync(new { error = "code" });
            return;
        }
        log.LogInformation("web app paired: {Name} ({Id})", ok.Client.Name, ok.Client.Id);
        SetCookie(res, ok.Token);
        await res.WriteAsJsonAsync(new { ok = true });
    }

    private static void SetCookie(HttpResponse res, string token) =>
        res.Cookies.Append(WebClients.CookieName, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            MaxAge = TimeSpan.FromDays(CookieDays),
            IsEssential = true,
        });

    private async Task Public(HttpContext ctx, string path)
    {
        var res = ctx.Response;
        switch (path)
        {
            case "/nookpad.mobileconfig":
                res.Headers.ContentDisposition = "attachment; filename=\"Nookpad.mobileconfig\"";
                res.ContentType = "application/x-apple-aspen-config";
                await res.WriteAsync(WebCa.Profile(ca.Ca, Environment.MachineName));
                break;
            case "/nookpad-ca.crt" or "/nookpad-ca.cer":
                res.Headers.ContentDisposition = $"attachment; filename=\"Nookpad-CA{Path.GetExtension(path)}\"";
                res.ContentType = "application/x-x509-ca-cert";
                await res.Body.WriteAsync(ca.Ca.RawData);
                break;
            case "/manifest.webmanifest":
                res.ContentType = "application/manifest+json";
                await res.WriteAsync(Manifest);
                break;
            case "/apple-touch-icon.png" or "/apple-touch-icon-precomposed.png":
                res.Headers.CacheControl = "no-cache";
                await Resource(res, "apple-touch-icon.png", "image/png");
                break;
            default:
                await Resource(res, "www" + path, ContentType(path));
                break;
        }
    }

    internal const string Manifest = """
        {"name":"Nookpad","short_name":"Nookpad","start_url":"/","scope":"/","display":"standalone","background_color":"#06080b","theme_color":"#06080b","icons":[{"src":"/apple-touch-icon.png","sizes":"180x180","type":"image/png","purpose":"any"}]}
        """;

    /// <summary>
    /// The panel's index.html marked as the web app: the home screen tags (full screen, the status bar over the panel), the
    /// manifest, and a class the panel's style uses for the screen's safe areas.
    /// </summary>
    private static async Task Panel(HttpResponse res)
    {
        using var s = AppPaths.Resource("www/index.html");
        if (s is null) { res.StatusCode = StatusCodes.Status404NotFound; return; }
        using var r = new StreamReader(s);
        res.ContentType = "text/html; charset=utf-8";
        await res.WriteAsync(PanelHtml(await r.ReadToEndAsync()));
    }

    /// <summary>
    /// The page the Home Screen opens: the panel is landscape only and Safari cannot hold the screen sideways, so it
    /// shows the panel in a landscape frame that it turns a quarter while the device stands upright.
    /// </summary>
    private static async Task Shell(HttpResponse res)
    {
        using var s = AppPaths.Resource("webapp-shell.html");
        if (s is null) { await Panel(res); return; }
        using var r = new StreamReader(s);
        res.ContentType = "text/html; charset=utf-8";
        await res.WriteAsync(ShellHtml(await r.ReadToEndAsync()));
    }

    internal static string ShellHtml(string shell) => shell.Replace("</head>", HeadTags + "</head>");

    internal static string PanelHtml(string index) => index
        .Replace("<html lang=\"en\">", "<html lang=\"en\" class=\"web-app\">")
        .Replace("</head>", HeadTags + "</head>");

    internal const string HeadTags = """
        <meta name="apple-mobile-web-app-capable" content="yes">
        <meta name="mobile-web-app-capable" content="yes">
        <meta name="apple-mobile-web-app-status-bar-style" content="black-translucent">
        <meta name="apple-mobile-web-app-title" content="Nookpad">
        <meta name="theme-color" content="#06080b">
        <link rel="manifest" href="/manifest.webmanifest">
        <link rel="apple-touch-icon" href="/apple-touch-icon.png">

        """;

    private static async Task Resource(HttpResponse res, string name, string type)
    {
        var s = AppPaths.Resource(name);
        if (s is null) { res.StatusCode = StatusCodes.Status404NotFound; return; }
        await using (s) await Send(res, s, type);
    }

    private static async Task Send(HttpResponse res, Stream s, string type)
    {
        res.ContentType = type;
        await s.CopyToAsync(res.Body);
    }

    private static string ContentType(string file) => Path.GetExtension(file) switch
    {
        ".html" => "text/html; charset=utf-8",
        ".js" => "text/javascript; charset=utf-8",
        ".css" => "text/css; charset=utf-8",
        ".png" => "image/png",
        ".svg" => "image/svg+xml",
        _ => "application/octet-stream",
    };

    private sealed record PairBody(string? Code, string? Kind);
}
