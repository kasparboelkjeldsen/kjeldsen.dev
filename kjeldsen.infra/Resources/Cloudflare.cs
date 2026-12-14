using Pulumi;
using CloudflareProvider = Pulumi.Cloudflare;

namespace Kjeldsen.Infra;

/// <summary>
/// DNS and the CDN in front of the site, since 2026-12-14.
///
/// The zone moved from Azure DNS to Cloudflare, and Cloudflare's proxy replaced Front Door for
/// kjeldsen.dev, www and tpg: cheaper, and Front Door had started answering 502 on its cached
/// paths. The proxied hostnames are CNAMEs straight to the App Services. Each app has the
/// hostname bound, verified through the asuid TXT records here, and Cloudflare connects with SSL
/// mode "full" (not strict), because the origin presents the *.azurewebsites.net certificate.
///
/// umbraco.kjeldsen.dev stays DNS-only: the backoffice and the frontend's delivery API calls go
/// straight to the backend, as they did under Front Door.
///
/// Every record was created by hand or by Cloudflare's onboarding scan, so each carries an
/// ImportId: the first `pulumi up` adopts it instead of creating a duplicate, and the ImportId
/// can be removed afterwards. The zone itself is not a resource here; it is addressed by id.
///
/// The provider reads its token from stack config `cloudflare:apiToken` (secret). The token
/// lives in Key Vault kjdevkv as cloudflare-api-token.
/// </summary>
public static class Cloudflare
{
    public const string ZoneId = "20b499650398a91a29ffd81709f7f9a4";

    const string AppServiceVerificationId = "BFA1B76815118420A6F5F74178088434C0BF88A8FBE88604CA3BA2D384F941ED";

    // Proxied records use Cloudflare's automatic TTL, 1.
    const int Automatic = 1;

    public static void Create(Output<string> frontendHostName, Output<string> backendHostName)
    {
        // The site, through Cloudflare's proxy. The apex is a CNAME, which Cloudflare flattens.
        Record("cf-apex-cname", "6bc45c1f70176b1b1e4e18a08e301da4", "CNAME", "kjeldsen.dev", frontendHostName, proxied: true, Automatic);
        Record("cf-www-cname", "c634aa2304cc73e978caf0e9c0e0bf8e", "CNAME", "www.kjeldsen.dev", frontendHostName, proxied: true, Automatic);
        // The Project Game. Its App Service is not in this stack, hence the literal.
        Record("cf-tpg-cname", "ebcbd1e51b0eab81da18fa0ca8a8238a", "CNAME", "tpg.kjeldsen.dev", Output.Create("kjdev-app-tpg.azurewebsites.net"), proxied: true, Automatic);

        // The CMS, unproxied.
        Record("cf-umbraco-cname", "5f3cc75e8071938139284fdb3d8a2372", "CNAME", "umbraco.kjeldsen.dev", backendHostName, proxied: false, 300);

        // App Service domain verification, one per bound hostname.
        Txt("cf-asuid-txt", "494af7b0b9184fedeca050b73f796828", "asuid.kjeldsen.dev", AppServiceVerificationId, 120);
        Txt("cf-asuid-www-txt", "d78d87d0fc59b4204d9dd76bcf9fbfc0", "asuid.www.kjeldsen.dev", AppServiceVerificationId, 120);
        Txt("cf-asuid-tpg-txt", "e0f3da55af908a425ca9ee8e6ca733bc", "asuid.tpg.kjeldsen.dev", AppServiceVerificationId, 120);
        Txt("cf-asuid-umbraco-txt", "a66c85b7b0dd4d03df55e211d675bab7", "asuid.umbraco.kjeldsen.dev", AppServiceVerificationId, 3600);

        // Front Door's domain validation tokens, carried over from Azure DNS. They only matter while
        // the Front Door custom domains still exist; delete them together with Front Door.
        Txt("cf-dnsauth-txt", "71931415e0d1ead23bc54d3f442dcbac", "_dnsauth.kjeldsen.dev", "_4sqyjuj4e1pnvyzgssap0b1vo5r3gjf", Automatic);
        Txt("cf-dnsauth-www-txt", "3350bec0fec06092b3fe7e7dc7e67b71", "_dnsauth.www.kjeldsen.dev", "_z4xb7h7ei6hn64c08wgpgib6an2c319", 3600);
        Txt("cf-dnsauth-tpg-txt", "9ebe1d6d018a7a982827b91e50f58d54", "_dnsauth.tpg.kjeldsen.dev", "_zzvvruyt56cuycj6uwts9vqvc3leoij", 3600);
        Txt("cf-dnsauth-umbraco-txt", "e9ab305b80f590959ea6777648ea0497", "_dnsauth.umbraco.kjeldsen.dev", "_jks1ewv12bfw5bq8woulrsrniy4sc1v", 3600);
        Record("cf-cdnverify-cname", "b32dc247866508d6b1c371176ce2a397", "CNAME", "cdnverify.kjeldsen.dev", Output.Create("cdnverify.kjeldsen-dev.azureedge.net"), proxied: false, 3600);

        // "full", not "strict": see the summary. Flexible would talk HTTP to App Service, which
        // redirects to HTTPS, and loop.
        Setting("cf-setting-ssl", "ssl", "full");
        Setting("cf-setting-always-use-https", "always_use_https", "on");
    }

    static void Record(string name, string recordId, string type, string host, Output<string> content, bool proxied, int ttl) =>
        _ = new CloudflareProvider.DnsRecord(name, new()
        {
            ZoneId = ZoneId,
            Name = host,
            Type = type,
            Content = content,
            Proxied = proxied,
            Ttl = ttl,
        }, new CustomResourceOptions
        {
            ImportId = $"{ZoneId}/{recordId}",
            Protect = true,
        });

    // Cloudflare stores TXT content with its quotes; writing it the same way keeps the import clean.
    static void Txt(string name, string recordId, string host, string value, int ttl) =>
        Record(name, recordId, "TXT", host, Output.Create($"\"{value}\""), proxied: false, ttl);

    static void Setting(string name, string settingId, string value) =>
        _ = new CloudflareProvider.ZoneSetting(name, new()
        {
            ZoneId = ZoneId,
            SettingId = settingId,
            Value = value,
        }, new CustomResourceOptions
        {
            ImportId = $"{ZoneId}/{settingId}",
            Protect = true,
        });
}
