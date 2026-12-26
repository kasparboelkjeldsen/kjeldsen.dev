using Pulumi;
using AzureNative = Pulumi.AzureNative;

namespace Kjeldsen.Infra;

/// <summary>
/// The Project Game at tpg.kjeldsen.dev: a party game that borrows this site's infrastructure.
/// Source: the separate theprojectgame repository.
///
/// One Node web app serves the game's web pages, its API and its WebSocket on a single origin.
/// It runs as a second app on the Umbraco backend's B1 plan and is reached through one more
/// custom domain and route on the existing Front Door.
///
/// These resources were created with the Azure CLI on 2026-11-27 (the state passphrase was not at
/// hand) and are NOT IN PULUMI STATE YET: import them first, with the commands in README.md
/// ("The Project Game: pending import"), or `pulumi up` will try to create them a second time.
/// They are not protected: after the party the whole file, and the resources, can go.
///
/// App settings (keys for the host and big screen, the Delivery API key, the Anthropic key) are
/// not declared here. They are set on the app directly, like the other apps' settings, because
/// this repository is public.
/// </summary>
public static class Game
{
    public static AzureNative.Web.WebApp Create(
        AzureNative.Resources.ResourceGroup resourceGroup,
        AzureNative.Dns.Zone dnsZone,
        AzureNative.Web.WebApp backendApp,
        AzureNative.Cdn.AFDEndpoint frontDoorEndpoint)
    {
    const string profileName = "kjdev-fd";

    var kjdev_app_tpg = new AzureNative.Web.WebApp("kjdev-app-tpg", new()
    {
        // One instance holds the whole game in memory, so no affinity cookie is needed.
        ClientAffinityEnabled = false,
        Enabled = true,
        HttpsOnly = true,
        Kind = "app,linux",
        Location = "West Europe",
        Name = "kjdev-app-tpg",
        PublicNetworkAccess = "Enabled",
        Reserved = true,
        ResourceGroupName = resourceGroup.Name,
        // Shares the backend's plan: one B1 instance for Umbraco and the game together.
        ServerFarmId = backendApp.ServerFarmId!,
        SiteConfig = new AzureNative.Web.Inputs.SiteConfigArgs
        {
            // Game state lives in memory. An app that is unloaded for being idle would forget the
            // lobby between two players joining.
            AlwaysOn = true,
            AppCommandLine = "node apps/server/dist/server.mjs",
            FtpsState = AzureNative.Web.FtpsState.Disabled,
            Http20Enabled = true,
            LinuxFxVersion = "NODE|22-lts",
            MinTlsVersion = AzureNative.Web.SupportedTlsVersions.SupportedTlsVersions_1_2,
            NumberOfWorkers = 1,
            // Every phone, the big screen and the host hold one WebSocket each.
            WebSocketsEnabled = true,
        },
        Tags =
        {
            { "environment", "production" },
            { "project", "theprojectgame" },
        },
    });

    // A single origin has nothing to fail over to, so the group carries no health probe.
    var og_tpg = new AzureNative.Cdn.AFDOriginGroup("og-tpg", new()
    {
        LoadBalancingSettings = new AzureNative.Cdn.Inputs.LoadBalancingSettingsParametersArgs
        {
            AdditionalLatencyInMilliseconds = 50,
            SampleSize = 4,
            SuccessfulSamplesRequired = 3,
        },
        OriginGroupName = "tpg",
        ProfileName = profileName,
        ResourceGroupName = resourceGroup.Name,
        SessionAffinityState = AzureNative.Cdn.EnabledState.Disabled,
    });

    var origin_tpg = new AzureNative.Cdn.AFDOrigin("origin-tpg", new()
    {
        EnabledState = AzureNative.Cdn.EnabledState.Enabled,
        EnforceCertificateNameCheck = true,
        HostName = kjdev_app_tpg.DefaultHostName,
        HttpPort = 80,
        HttpsPort = 443,
        OriginGroupName = og_tpg.Name,
        OriginHostHeader = kjdev_app_tpg.DefaultHostName,
        OriginName = "tpg",
        Priority = 1,
        ProfileName = profileName,
        ResourceGroupName = resourceGroup.Name,
        Weight = 1000,
    });

    var domain_tpg = new AzureNative.Cdn.AFDCustomDomain("domain-tpg", new()
    {
        AzureDnsZone = new AzureNative.Cdn.Inputs.ResourceReferenceArgs
        {
            Id = dnsZone.Id,
        },
        CustomDomainName = "tpg-kjeldsen-dev",
        HostName = "tpg.kjeldsen.dev",
        ProfileName = profileName,
        ResourceGroupName = resourceGroup.Name,
        TlsSettings = new AzureNative.Cdn.Inputs.AFDDomainHttpsParametersArgs
        {
            CertificateType = AzureNative.Cdn.AfdCertificateType.ManagedCertificate,
            MinimumTlsVersion = AzureNative.Cdn.AfdMinimumTlsVersion.TLS12,
        },
    });

    // Front Door proves ownership of the name through this record before it issues the certificate.
    var dns_dnsauth_tpg_txt = new AzureNative.Dns.RecordSet("dns-dnsauth-tpg-txt", new()
    {
        RecordType = "TXT",
        RelativeRecordSetName = "_dnsauth.tpg",
        ResourceGroupName = resourceGroup.Name,
        Ttl = 3600.0,
        TxtRecords = new[]
        {
            new AzureNative.Dns.Inputs.TxtRecordArgs
            {
                Value = new[]
                {
                    domain_tpg.ValidationProperties.Apply(v => v.ValidationToken),
                },
            },
        },
        ZoneName = dnsZone.Name,
    });

    var dns_tpg_cname = new AzureNative.Dns.RecordSet("dns-tpg-cname", new()
    {
        CnameRecord = new AzureNative.Dns.Inputs.CnameRecordArgs
        {
            Cname = frontDoorEndpoint.HostName,
        },
        RecordType = "CNAME",
        RelativeRecordSetName = "tpg",
        ResourceGroupName = resourceGroup.Name,
        Ttl = 3600.0,
        ZoneName = dnsZone.Name,
    });

    // No cache configuration: nothing on this route is cached, and WebSocket upgrades pass through.
    // The two nested ids are literals in Azure's own lowercase form, for the reason given in
    // README.md ("Cross-references, and where they stop"); DependsOn carries the ordering.
    var route_tpg = new AzureNative.Cdn.Route("route-tpg", new()
    {
        CustomDomains = new[]
        {
            new AzureNative.Cdn.Inputs.ActivatedResourceReferenceArgs
            {
                Id = "/subscriptions/e544652d-b079-448d-b112-5e46db72c8f7/resourcegroups/kjdev-rg/providers/Microsoft.Cdn/profiles/kjdev-fd/customdomains/tpg-kjeldsen-dev",
            },
        },
        EnabledState = AzureNative.Cdn.EnabledState.Enabled,
        EndpointName = frontDoorEndpoint.Name,
        ForwardingProtocol = AzureNative.Cdn.ForwardingProtocol.HttpsOnly,
        HttpsRedirect = AzureNative.Cdn.HttpsRedirect.Enabled,
        LinkToDefaultDomain = AzureNative.Cdn.LinkToDefaultDomain.Disabled,
        OriginGroup = new AzureNative.Cdn.Inputs.ResourceReferenceArgs
        {
            Id = "/subscriptions/e544652d-b079-448d-b112-5e46db72c8f7/resourcegroups/kjdev-rg/providers/Microsoft.Cdn/profiles/kjdev-fd/origingroups/tpg",
        },
        PatternsToMatch = new[]
        {
            "/*",
        },
        ProfileName = profileName,
        ResourceGroupName = resourceGroup.Name,
        RouteName = "tpg",
        SupportedProtocols =
        {
            AzureNative.Cdn.AFDEndpointProtocols.Http,
            AzureNative.Cdn.AFDEndpointProtocols.Https,
        },
    }, new CustomResourceOptions
    {
        DependsOn = { og_tpg, origin_tpg, domain_tpg, dns_dnsauth_tpg_txt, dns_tpg_cname },
    });

    return kjdev_app_tpg;
    }
}
