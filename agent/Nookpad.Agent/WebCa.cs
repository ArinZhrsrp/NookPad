using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Xml;

namespace Nookpad.Agent;

/// <summary>
/// The certificates of the web app port (an iPhone or iPad in Safari, see <see cref="WebApp"/>). Safari cannot pin a
/// certificate the way the Nookpad apps pin the Wi-Fi port's, so the phone trusts a small certificate authority of this
/// computer instead: the owner installs it once as a profile and turns on full trust for it. That CA signs the port's
/// server certificate, which iOS accepts only within Apple's TLS rules (P-256, SHA-256, serverAuth, every address and
/// name in the SAN, at most 825 days). The server certificate is issued again from the same CA when an address is new or
/// its end is near, so the phone never installs anything again. The Wi-Fi port's pinned certificate is not touched.
/// </summary>
public sealed class WebCa
{
    /// <summary>Days a server certificate lasts: under the 398 Apple allows public CAs, well under the 825 it allows any.</summary>
    public const int ServerDays = 397;
    /// <summary>A server certificate this close to its end is issued again.</summary>
    public const int RenewDays = 30;
    /// <summary>How long a server certificate is used before the addresses are looked at again (on the next handshake).</summary>
    private const long RecheckMs = 30_000;

    private readonly string _dir;
    private readonly Func<IReadOnlyList<string>> _addresses;
    private readonly Func<IReadOnlyList<string>> _names;
    private readonly Func<DateTimeOffset> _now;
    private readonly Lock _lock = new();
    private X509Certificate2 _server;
    private long _checkedAt;

    public X509Certificate2 Ca { get; }

    public WebCa(string dir, Func<IReadOnlyList<string>>? addresses = null, Func<IReadOnlyList<string>>? names = null,
        Func<DateTimeOffset>? now = null)
    {
        _dir = dir;
        _addresses = addresses ?? Lan.Addresses;
        _names = names ?? HostNames;
        _now = now ?? (() => DateTimeOffset.UtcNow);
        Directory.CreateDirectory(dir);
        Ca = LoadOrCreateCa();
        _server = Load(Path.Combine(dir, ServerFile)) is { } kept && Covers(kept, Ca, _addresses(), _names(), _now()) ? kept : Issue();
        _checkedAt = Environment.TickCount64;
    }

    private const string CaFile = "web-ca.pfx";
    private const string ServerFile = "web-cert.pfx";

    /// <summary>
    /// The server certificate for a handshake (Kestrel's certificate selector). The addresses are read at most every 30
    /// seconds; a new one (the laptop joined another network, Tailscale came up) gets a new certificate from the same CA.
    /// </summary>
    public X509Certificate2 Server() => Server(false);

    /// <summary><paramref name="now"/>: look at the addresses at once (tests).</summary>
    internal X509Certificate2 Server(bool now)
    {
        lock (_lock)
        {
            if (!now && Environment.TickCount64 - _checkedAt < RecheckMs) return _server;
            _checkedAt = Environment.TickCount64;
            if (!Covers(_server, Ca, _addresses(), _names(), _now())) _server = Issue();
            return _server;
        }
    }

    private X509Certificate2 Issue()
    {
        using var cert = IssueServer(Ca, _addresses(), _names(), _now());
        return Save(Path.Combine(_dir, ServerFile), cert);
    }

    private X509Certificate2 LoadOrCreateCa()
    {
        var path = Path.Combine(_dir, CaFile);
        if (Load(path) is { HasPrivateKey: true } ca && ca.NotAfter.ToUniversalTime() > _now().UtcDateTime.AddDays(ServerDays)) return ca;
        using var created = CreateCa(Environment.MachineName, _now());
        return Save(path, created);
    }

    private static X509Certificate2? Load(string path)
    {
        if (!File.Exists(path)) return null;
        AppPaths.RestrictToOwner(path);
        try { return X509CertificateLoader.LoadPkcs12FromFile(path, null, X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.Exportable); }
        catch { return null; } // corrupt: made again
    }

    /// <summary>Written owner-only like the Wi-Fi certificate, and loaded back from the file so Windows TLS (SChannel) gets a persisted key.</summary>
    private static X509Certificate2 Save(string path, X509Certificate2 cert)
    {
        var tmp = path + ".tmp";
        using (var dst = AppPaths.CreatePrivate(tmp)) dst.Write(cert.Export(X509ContentType.Pfx));
        File.Move(tmp, path, true);
        return X509CertificateLoader.LoadPkcs12FromFile(path, null, X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.Exportable);
    }

    /// <summary>
    /// A root CA for this computer. iOS lists it by its common name in Certificate Trust Settings, so that is
    /// "Nookpad (computer name)"; the short random unit keeps two computers of the same name apart.
    /// </summary>
    internal static X509Certificate2 CreateCa(string pc, DateTimeOffset now)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var name = new X500DistinguishedNameBuilder();
        name.AddCommonName($"Nookpad ({Clean(pc)})");
        name.AddOrganizationName("Nookpad");
        name.AddOrganizationalUnitName(Convert.ToHexString(RandomNumberGenerator.GetBytes(4)));
        var req = new CertificateRequest(name.Build(), key, HashAlgorithmName.SHA256);
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 0, true));
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
        req.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(req.PublicKey, false));
        return req.CreateSelfSigned(now.AddDays(-1), now.AddYears(20));
    }

    /// <summary>A server certificate for these addresses and host names, signed by <paramref name="ca"/>.</summary>
    internal static X509Certificate2 IssueServer(X509Certificate2 ca, IEnumerable<string> addresses, IEnumerable<string> names, DateTimeOffset now)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var req = new CertificateRequest($"CN=Nookpad web app ({Clean(Environment.MachineName)})", key, HashAlgorithmName.SHA256);
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], false)); // server auth
        var san = new SubjectAlternativeNameBuilder();
        foreach (var a in addresses.Distinct()) if (IPAddress.TryParse(a, out var ip)) san.AddIpAddress(ip);
        foreach (var n in names.Select(n => n.ToLowerInvariant()).Distinct()) san.AddDnsName(n);
        req.CertificateExtensions.Add(san.Build());
        req.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(req.PublicKey, false));
        req.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(ca, true, false));
        var from = now.AddHours(-1);
        var until = from.AddDays(ServerDays);
        if (until > ca.NotAfter) until = ca.NotAfter;
        var serial = RandomNumberGenerator.GetBytes(16);
        serial[0] &= 0x7f; // a positive serial number
        using var cert = req.Create(ca, from, until, serial);
        return cert.CopyWithPrivateKey(key);
    }

    /// <summary>
    /// True while <paramref name="server"/> still serves: signed by this CA, every address and name in its SAN, and more
    /// than <see cref="RenewDays"/> days left. An address that went away may stay in it; that is harmless.
    /// </summary>
    internal static bool Covers(X509Certificate2 server, X509Certificate2 ca, IEnumerable<string> addresses, IEnumerable<string> names, DateTimeOffset now)
    {
        if (!server.HasPrivateKey || server.NotAfter.ToUniversalTime() < now.UtcDateTime.AddDays(RenewDays) || server.NotBefore.ToUniversalTime() > now.UtcDateTime) return false;
        var caKey = ca.Extensions.OfType<X509SubjectKeyIdentifierExtension>().FirstOrDefault()?.SubjectKeyIdentifierBytes;
        var issuedBy = server.Extensions.OfType<X509AuthorityKeyIdentifierExtension>().FirstOrDefault()?.KeyIdentifier;
        if (caKey is null || issuedBy is null || !caKey.Value.Span.SequenceEqual(issuedBy.Value.Span)) return false;
        var san = server.Extensions.OfType<X509SubjectAlternativeNameExtension>().FirstOrDefault();
        if (san is null) return false;
        var ips = san.EnumerateIPAddresses().Select(i => i.ToString()).ToHashSet();
        var dns = san.EnumerateDnsNames().ToHashSet(StringComparer.OrdinalIgnoreCase);
        return addresses.All(a => !IPAddress.TryParse(a, out var ip) || ips.Contains(ip.ToString())) && names.All(dns.Contains);
    }

    /// <summary>This computer's host name, alone and with .local (the name Bonjour answers for on macOS and most Linux).</summary>
    public static IReadOnlyList<string> HostNames()
    {
        string host;
        try { host = Dns.GetHostName(); } catch (SocketException) { return []; }
        var label = host.Split('.')[0].ToLowerInvariant();
        // only a name a certificate can carry: a host name with spaces or other characters is left out, the addresses still work
        if (label.Length is 0 or > 63 || !label.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') || label.StartsWith('-') || label.EndsWith('-')) return [];
        return [label, label + ".local"];
    }

    private static string Clean(string s) => new(s.Where(c => c >= ' ' && c != '\u007f').Take(40).ToArray());

    /// <summary>The CA's SHA-256 fingerprint, lower-case hex.</summary>
    public static string Fingerprint(X509Certificate2 cert) => Convert.ToHexString(SHA256.HashData(cert.RawData)).ToLowerInvariant();

    /// <summary>
    /// The start of the CA's SHA-256 fingerprint as iOS writes it ("AB 12 CD 34 EF 56"): the settings page shows it, and
    /// the phone shows the whole fingerprint under the profile's certificate details, so a careful owner can compare.
    /// </summary>
    public static string Check(X509Certificate2 cert) =>
        string.Join(' ', Enumerable.Range(0, 6).Select(i => Fingerprint(cert).Substring(i * 2, 2).ToUpperInvariant()));

    /// <summary>
    /// The CA as an iOS configuration profile (com.apple.security.root). Its ids come from the CA's fingerprint, so a
    /// second download is the same profile and replaces the first instead of adding another.
    /// </summary>
    public static string Profile(X509Certificate2 ca, string pc)
    {
        var fp = Fingerprint(ca);
        string Uuid(string what) => new Guid(SHA256.HashData(Encoding.UTF8.GetBytes(what + fp))[..16]).ToString().ToUpperInvariant();
        var display = $"Nookpad ({Clean(pc)})";
        var sb = new StringBuilder();
        using (var w = XmlWriter.Create(sb, new XmlWriterSettings { Indent = true, Encoding = Encoding.UTF8, OmitXmlDeclaration = true }))
        {
            w.WriteDocType("plist", "-//Apple//DTD PLIST 1.0//EN", "http://www.apple.com/DTDs/PropertyList-1.0.dtd", null);
            w.WriteStartElement("plist");
            w.WriteAttributeString("version", "1.0");
            w.WriteStartElement("dict");
            w.WriteElementString("key", "PayloadContent");
            w.WriteStartElement("array");
            w.WriteStartElement("dict");
            Entry(w, "PayloadCertificateFileName", "nookpad-ca.cer");
            w.WriteElementString("key", "PayloadContent");
            w.WriteElementString("data", Convert.ToBase64String(ca.RawData));
            Entry(w, "PayloadDescription", "Lets this device trust the Nookpad agent on your computer for the Nookpad web app.");
            Entry(w, "PayloadDisplayName", display);
            Entry(w, "PayloadIdentifier", "app.nookpad.webca.cert." + fp[..16]);
            Entry(w, "PayloadType", "com.apple.security.root");
            Entry(w, "PayloadUUID", Uuid("cert"));
            w.WriteElementString("key", "PayloadVersion");
            w.WriteElementString("integer", "1");
            w.WriteEndElement();
            w.WriteEndElement();
            Entry(w, "PayloadDescription", "Installs the certificate authority of the Nookpad agent on your computer, so Safari can open the Nookpad web app without a warning. Remove this profile to stop trusting it.");
            Entry(w, "PayloadDisplayName", display);
            Entry(w, "PayloadIdentifier", "app.nookpad.webca." + fp[..16]);
            Entry(w, "PayloadOrganization", "Nookpad");
            w.WriteElementString("key", "PayloadRemovalDisallowed");
            w.WriteStartElement("false");
            w.WriteEndElement();
            Entry(w, "PayloadType", "Configuration");
            Entry(w, "PayloadUUID", Uuid("profile"));
            w.WriteElementString("key", "PayloadVersion");
            w.WriteElementString("integer", "1");
            w.WriteEndElement();
            w.WriteEndElement();
        }
        return "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" + sb + "\n";
    }

    private static void Entry(XmlWriter w, string key, string value)
    {
        w.WriteElementString("key", key);
        w.WriteElementString("string", value);
    }
}
