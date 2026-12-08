using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Nookpad.Agent;
using Xunit;

// Enter code: the six-digit code the app types instead of scanning the pairing QR code. It belongs to the same pairing
// as the QR code (either uses up both), and only five wrong ones, from anyone, are allowed.
public sealed class PairingCodeTests
{
    private const long Now = 1_800_000_000_000;

    [Fact]
    public void TheTypedCodeIsSixDigitsAndWorksOnceForBothCodes()
    {
        var codes = new PairingCodes();
        var (qr, typed, expires, _) = codes.Start(Now);
        Assert.Matches("^[0-9]{6}$", typed);
        Assert.Equal(Now + PairingCodes.LifetimeMs, expires);
        Assert.Equal(PairingCodes.ClaimResult.Paired, codes.TryClaim(typed, Now + 1000));
        Assert.Equal(1, codes.Claims);
        // used up: the QR code of the same pairing no longer works either
        Assert.Equal(PairingCodes.ClaimResult.Expired, codes.TryClaim(typed, Now + 2000));
        Assert.False(codes.Claim(qr, Now + 2000));
        Assert.Equal(1, codes.Claims);
    }

    [Fact]
    public void AScannedQrCodeUsesUpTheTypedCode()
    {
        var codes = new PairingCodes();
        var (qr, typed, _, _) = codes.Start(Now);
        Assert.True(codes.Claim(qr, Now));
        Assert.Equal(PairingCodes.ClaimResult.Expired, codes.TryClaim(typed, Now));
    }

    [Theory]
    [InlineData("{0} {1}")]
    [InlineData("{0}-{1}")]
    public void TheTypedCodeMayBeGrouped(string format)
    {
        var codes = new PairingCodes();
        var (_, typed, _, _) = codes.Start(Now);
        Assert.Equal(PairingCodes.ClaimResult.Paired, codes.TryClaim(string.Format(format, typed[..3], typed[3..]), Now));
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("1234567")]
    [InlineData("12a456")]
    [InlineData("١٢٣٤٥٦")] // Arabic-Indic digits are not the code's ASCII ones
    public void OnlySixAsciiDigitsAreATypedCode(string text) => Assert.Null(PairingCodes.ShortForm(text));

    [Fact]
    public void AnExpiredOrCancelledTypedCodeSaysSo()
    {
        var codes = new PairingCodes();
        var (_, expired, _, _) = codes.Start(Now);
        Assert.Equal(PairingCodes.ClaimResult.Expired, codes.TryClaim(expired, Now + PairingCodes.LifetimeMs + 1));

        var (_, cancelled, _, attempt) = codes.Start(Now);
        codes.Cancel(attempt);
        Assert.Equal(PairingCodes.ClaimResult.Expired, codes.TryClaim(cancelled, Now));

        var (_, old, _, _) = codes.Start(Now);
        var (_, current, _, _) = codes.Start(Now);
        if (old != current) Assert.Equal(PairingCodes.ClaimResult.Wrong, codes.TryClaim(old, Now));
        Assert.Equal(PairingCodes.ClaimResult.Paired, codes.TryClaim(current, Now));
    }

    // Five wrong guesses, from any phone, drop the typed code; the QR code (128 bits) keeps working.
    [Fact]
    public void FiveWrongTypedCodesDropItButNotTheQrCode()
    {
        var codes = new PairingCodes();
        var (qr, typed, _, _) = codes.Start(Now);
        var wrong = ((int.Parse(typed) + 1) % 1_000_000).ToString("D6");
        for (var i = 1; i < PairingCodes.MaxShortFailures; i++)
            Assert.Equal(PairingCodes.ClaimResult.Wrong, codes.TryClaim(wrong, Now));
        Assert.False(codes.ShortLocked);
        Assert.Equal(PairingCodes.ClaimResult.TooManyTries, codes.TryClaim(wrong, Now));
        Assert.True(codes.ShortLocked);
        Assert.Equal(PairingCodes.ClaimResult.TooManyTries, codes.TryClaim(typed, Now)); // the right one too, now
        Assert.Equal(0, codes.Claims);
        Assert.True(codes.Claim(qr, Now));

        // a new pairing starts the count over
        var (_, next, _, _) = codes.Start(Now);
        Assert.False(codes.ShortLocked);
        Assert.Equal(PairingCodes.ClaimResult.Paired, codes.TryClaim(next, Now));
    }

    // Wrong QR codes are counted apart: noise against the long code does not use up the typed code's five tries.
    [Fact]
    public void WrongQrCodesDoNotCountAgainstTheTypedCode()
    {
        var codes = new PairingCodes();
        var (_, typed, _, _) = codes.Start(Now);
        for (var i = 0; i < PairingCodes.MaxShortFailures + 2; i++) Assert.False(codes.Claim("not-the-qr-code-" + i, Now));
        Assert.Equal(PairingCodes.ClaimResult.Paired, codes.TryClaim(typed, Now));
    }

    [Theory]
    [InlineData(PairingCodes.ClaimResult.Wrong, "wrong")]
    [InlineData(PairingCodes.ClaimResult.Expired, "expired")]
    [InlineData(PairingCodes.ClaimResult.TooManyTries, "too-many-tries")]
    public void ARefusalNamesItsReason(PairingCodes.ClaimResult result, string reason) => Assert.Equal(reason, PairingCodes.Reason(result));

    private static DefaultHttpContext Claim(string code, int port, bool https)
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Method = "POST";
        ctx.Request.Scheme = https ? "https" : "http";
        ctx.Connection.LocalPort = port;
        ctx.Request.ContentType = "application/json";
        ctx.Request.Body = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { code })));
        return ctx;
    }

    private static (int Status, JsonElement? Body) Read(IResult result)
    {
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode ?? 200;
        var value = (result as IValueHttpResult)?.Value;
        return (status, value is null ? null : JsonSerializer.SerializeToElement(value));
    }

    // The claim is answered only over TLS on the Wi-Fi port, whose certificate is the one the phone checked. The same
    // request on the local port, the USB port or without TLS is refused and leaves the code usable.
    [Theory]
    [InlineData(8765, true)]
    [InlineData(8766, false)]
    [InlineData(8768, true)]
    public async Task AClaimOffTheWifiTlsPortIsRefusedAndKeepsTheCode(int port, bool https)
    {
        var dir = Directory.CreateTempSubdirectory("nookpad-claim-port-").FullName;
        try
        {
            var cfg = new ConfigStore(Path.Combine(dir, "config.json"));
            Assert.Null(cfg.Save("""{"lan":{"enabled":true}}"""));
            using var cert = Lan.Certificate(dir);
            var codes = new PairingCodes();
            var (qr, typed, _, _) = codes.Start(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            foreach (var code in new[] { typed, qr })
            {
                var (status, body) = Read(await Program.ClaimPairingAsync(Claim(code, port, https).Request, cfg, codes, cert, 8766, NullLogger.Instance));
                Assert.Equal(StatusCodes.Status403Forbidden, status);
                Assert.Null(body);
            }
            Assert.Equal(PairingCodes.ClaimResult.Paired, codes.TryClaim(typed, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public async Task TheTypedCodeOverTheWifiPortGivesTheKeyAndAWrongOneSaysWhy()
    {
        var dir = Directory.CreateTempSubdirectory("nookpad-claim-code-").FullName;
        try
        {
            var cfg = new ConfigStore(Path.Combine(dir, "config.json"));
            Assert.Null(cfg.Save("""{"lan":{"enabled":true}}"""));
            using var cert = Lan.Certificate(dir);
            var codes = new PairingCodes();
            var (_, typed, _, _) = codes.Start(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            var wrong = ((int.Parse(typed) + 1) % 1_000_000).ToString("D6");

            var (status, body) = Read(await Program.ClaimPairingAsync(Claim(wrong, 8766, true).Request, cfg, codes, cert, 8766, NullLogger.Instance));
            Assert.Equal(StatusCodes.Status403Forbidden, status);
            Assert.Equal("wrong", body!.Value.GetProperty("error").GetString());

            (status, body) = Read(await Program.ClaimPairingAsync(Claim(typed, 8766, true).Request, cfg, codes, cert, 8766, NullLogger.Instance));
            Assert.Equal(200, status);
            Assert.Equal(cfg.Get().Lan.Token, body!.Value.GetProperty("token").GetString());
            Assert.Equal(Lan.Fingerprint(cert), body.Value.GetProperty("fingerprint").GetString());
            Assert.Equal(8766, body.Value.GetProperty("port").GetInt32());

            // used: a second phone with the same code is told it expired
            (status, body) = Read(await Program.ClaimPairingAsync(Claim(typed, 8766, true).Request, cfg, codes, cert, 8766, NullLogger.Instance));
            Assert.Equal(StatusCodes.Status403Forbidden, status);
            Assert.Equal("expired", body!.Value.GetProperty("error").GetString());
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public async Task TooManyWrongTypedCodesOverWifiAreReported()
    {
        var dir = Directory.CreateTempSubdirectory("nookpad-claim-tries-").FullName;
        try
        {
            var cfg = new ConfigStore(Path.Combine(dir, "config.json"));
            Assert.Null(cfg.Save("""{"lan":{"enabled":true}}"""));
            using var cert = Lan.Certificate(dir);
            var codes = new PairingCodes();
            var (qr, typed, _, _) = codes.Start(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            var wrong = ((int.Parse(typed) + 1) % 1_000_000).ToString("D6");
            string? last = null;
            for (var i = 0; i < PairingCodes.MaxShortFailures; i++)
                last = Read(await Program.ClaimPairingAsync(Claim(wrong, 8766, true).Request, cfg, codes, cert, 8766, NullLogger.Instance))
                    .Body!.Value.GetProperty("error").GetString();
            Assert.Equal("too-many-tries", last);
            var (status, body) = Read(await Program.ClaimPairingAsync(Claim(typed, 8766, true).Request, cfg, codes, cert, 8766, NullLogger.Instance));
            Assert.Equal(StatusCodes.Status403Forbidden, status);
            Assert.Equal("too-many-tries", body!.Value.GetProperty("error").GetString());
            // the QR code still pairs
            (status, _) = Read(await Program.ClaimPairingAsync(Claim(qr, 8766, true).Request, cfg, codes, cert, 8766, NullLogger.Instance));
            Assert.Equal(200, status);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
