using Pulumi;
using AzureNative = Pulumi.AzureNative;

namespace Kjeldsen.Infra;

/// <summary>
/// App Service plans and the two web apps: the Nuxt frontend and the Umbraco backoffice.
/// </summary>
public static class Compute
{
    public static (AzureNative.Web.WebApp Frontend, AzureNative.Web.WebApp Backend) Create(AzureNative.Resources.ResourceGroup resourceGroup)
    {
    var kjdev_asp_frontend = new AzureNative.Web.AppServicePlan("kjdev-asp-frontend", new()
    {
        AsyncScalingEnabled = false,
        ElasticScaleEnabled = false,
        HyperV = false,
        IsCustomMode = false,
        IsSpot = false,
        IsXenon = false,
        Kind = "linux",
        Location = "West Europe",
        MaximumElasticWorkerCount = 1,
        Name = "kjdev-asp-frontend",
        PerSiteScaling = false,
        Reserved = true,
        ResourceGroupName = resourceGroup.Name,
        Sku = new AzureNative.Web.Inputs.SkuDescriptionArgs
        {
            Capacity = 1,
            Family = "B",
            Name = "B1",
            Size = "B1",
            Tier = "Basic",
        },
        Tags = 
        {
            { "environment", "production" },
            { "project", "kjeldsen.dev" },
        },
        TargetWorkerCount = 0,
        TargetWorkerSizeId = 0,
        ZoneRedundant = false,
    }, new CustomResourceOptions
    {
        Protect = true,
    });

    var kjdev_asp_backend = new AzureNative.Web.AppServicePlan("kjdev-asp-backend", new()
    {
        AsyncScalingEnabled = false,
        ElasticScaleEnabled = false,
        HyperV = false,
        IsCustomMode = false,
        IsSpot = false,
        IsXenon = false,
        Kind = "linux",
        Location = "West Europe",
        MaximumElasticWorkerCount = 1,
        Name = "kjdev-asp-backend",
        PerSiteScaling = false,
        Reserved = true,
        ResourceGroupName = resourceGroup.Name,
        Sku = new AzureNative.Web.Inputs.SkuDescriptionArgs
        {
            Capacity = 1,
            Family = "B",
            Name = "B1",
            Size = "B1",
            Tier = "Basic",
        },
        Tags = 
        {
            { "environment", "production" },
            { "project", "kjeldsen.dev" },
        },
        TargetWorkerCount = 0,
        TargetWorkerSizeId = 0,
        ZoneRedundant = false,
    }, new CustomResourceOptions
    {
        Protect = true,
    });

    var kjdev_app_frontend = new AzureNative.Web.WebApp("kjdev-app-frontend", new()
    {
        // Off since 2026-12-14: the ARRAffinity cookie on every response stopped Cloudflare caching
        // anything. One instance, so nothing to be affine to.
        ClientAffinityEnabled = false,
        ClientAffinityProxyEnabled = false,
        ClientCertEnabled = false,
        ClientCertMode = AzureNative.Web.ClientCertMode.Required,
        ContainerSize = 0,
        CustomDomainVerificationId = "BFA1B76815118420A6F5F74178088434C0BF88A8FBE88604CA3BA2D384F941ED",
        DailyMemoryTimeQuota = 0,
        Enabled = true,
        EndToEndEncryptionEnabled = false,
        HostNameSslStates = new[]
        {
            new AzureNative.Web.Inputs.HostNameSslStateArgs
            {
                HostType = AzureNative.Web.HostType.Standard,
                Name = "kjdev-app-frontend.azurewebsites.net",
                SslState = AzureNative.Web.SslState.Disabled,
            },
            new AzureNative.Web.Inputs.HostNameSslStateArgs
            {
                HostType = AzureNative.Web.HostType.Repository,
                Name = "kjdev-app-frontend.scm.azurewebsites.net",
                SslState = AzureNative.Web.SslState.Disabled,
            },
            // Bound for Cloudflare (Cloudflare.cs), without certificates: Cloudflare connects in
            // "full" mode and accepts the azurewebsites.net certificate.
            new AzureNative.Web.Inputs.HostNameSslStateArgs
            {
                HostType = AzureNative.Web.HostType.Standard,
                Name = "kjeldsen.dev",
                SslState = AzureNative.Web.SslState.Disabled,
            },
            new AzureNative.Web.Inputs.HostNameSslStateArgs
            {
                HostType = AzureNative.Web.HostType.Standard,
                Name = "www.kjeldsen.dev",
                SslState = AzureNative.Web.SslState.Disabled,
            },
        },
        HostNamesDisabled = false,
        HttpsOnly = true,
        HyperV = false,
        IpMode = AzureNative.Web.IPMode.IPv4,
        IsXenon = false,
        KeyVaultReferenceIdentity = "SystemAssigned",
        Kind = "app,linux",
        Location = "West Europe",
        Name = "kjdev-app-frontend",
        OutboundVnetRouting = new AzureNative.Web.Inputs.OutboundVnetRoutingArgs
        {
            AllTraffic = false,
            ApplicationTraffic = false,
            BackupRestoreTraffic = false,
            ContentShareTraffic = false,
            ImagePullTraffic = false,
        },
        PublicNetworkAccess = "Enabled",
        RedundancyMode = AzureNative.Web.RedundancyMode.None,
        Reserved = true,
        ResourceGroupName = resourceGroup.Name,
        ScmSiteAlsoStopped = false,
        ServerFarmId = kjdev_asp_frontend.Id,
        SiteConfig = new AzureNative.Web.Inputs.SiteConfigArgs
        {
            AcrUseManagedIdentityCreds = false,
            AlwaysOn = false,
            AppCommandLine = "",
            AutoHealEnabled = false,
            DefaultDocuments = new[]
            {
                "Default.htm",
                "Default.html",
                "Default.asp",
                "index.htm",
                "index.html",
                "iisstart.htm",
                "default.aspx",
                "index.php",
                "hostingstart.html",
            },
            DetailedErrorLoggingEnabled = false,
            ElasticWebAppScaleLimit = 0,
            FtpsState = AzureNative.Web.FtpsState.FtpsOnly,
            FunctionsRuntimeScaleMonitoringEnabled = false,
            Http20Enabled = true,
            Http20ProxyFlag = 0,
            HttpLoggingEnabled = false,
            IpSecurityRestrictions = new[]
            {
                new AzureNative.Web.Inputs.IpSecurityRestrictionArgs
                {
                    Action = "Allow",
                    Description = "Allow all access",
                    IpAddress = "Any",
                    Name = "Allow all",
                    Priority = 2147483647,
                },
            },
            LinuxFxVersion = "NODE|24-lts",
            LoadBalancing = AzureNative.Web.SiteLoadBalancing.LeastRequests,
            LocalMySqlEnabled = false,
            LogsDirectorySizeLimit = 35,
            ManagedPipelineMode = AzureNative.Web.ManagedPipelineMode.Integrated,
            MinTlsVersion = AzureNative.Web.SupportedTlsVersions.SupportedTlsVersions_1_2,
            MinimumElasticInstanceCount = 1,
            NetFrameworkVersion = "v4.0",
            NodeVersion = "",
            NumberOfWorkers = 1,
            PhpVersion = "",
            PowerShellVersion = "",
            PreWarmedInstanceCount = 0,
            PublishingUsername = "$kjdev-app-frontend",
            PythonVersion = "",
            RemoteDebuggingEnabled = false,
            RemoteDebuggingVersion = "VS2022",
            RequestTracingEnabled = false,
            ScmIpSecurityRestrictions = new[]
            {
                new AzureNative.Web.Inputs.IpSecurityRestrictionArgs
                {
                    Action = "Allow",
                    Description = "Allow all access",
                    IpAddress = "Any",
                    Name = "Allow all",
                    Priority = 2147483647,
                },
            },
            ScmIpSecurityRestrictionsUseMain = false,
            ScmMinTlsVersion = AzureNative.Web.SupportedTlsVersions.SupportedTlsVersions_1_2,
            ScmType = AzureNative.Web.ScmType.VSTSRM,
            Use32BitWorkerProcess = true,
            VirtualApplications = new[]
            {
                new AzureNative.Web.Inputs.VirtualApplicationArgs
                {
                    PhysicalPath = "site\\wwwroot",
                    PreloadEnabled = false,
                    VirtualPath = "/",
                },
            },
            VnetName = "",
            VnetPrivatePortsCount = 0,
            VnetRouteAllEnabled = false,
            WebSocketsEnabled = false,
            WindowsFxVersion = "NODE|24-lts",
        },
        StorageAccountRequired = false,
        Tags = 
        {
            { "environment", "production" },
            { "project", "kjeldsen.dev" },
        },
    }, new CustomResourceOptions
    {
        Protect = true,
    });

    var kjdev_app_backend = new AzureNative.Web.WebApp("kjdev-app-backend", new()
    {
        AutoGeneratedDomainNameLabelScope = AzureNative.Web.AutoGeneratedDomainNameLabelScope.TenantReuse,
        ClientAffinityEnabled = false,
        ClientAffinityProxyEnabled = false,
        ClientCertEnabled = false,
        ClientCertMode = AzureNative.Web.ClientCertMode.Required,
        ContainerSize = 0,
        CustomDomainVerificationId = "BFA1B76815118420A6F5F74178088434C0BF88A8FBE88604CA3BA2D384F941ED",
        DailyMemoryTimeQuota = 0,
        Enabled = true,
        EndToEndEncryptionEnabled = false,
        HostNameSslStates = new[]
        {
            new AzureNative.Web.Inputs.HostNameSslStateArgs
            {
                HostType = AzureNative.Web.HostType.Repository,
                Name = "kjdev-app-backend-eqhhguczfrh6gndg.scm.westeurope-01.azurewebsites.net",
                SslState = AzureNative.Web.SslState.Disabled,
            },
            new AzureNative.Web.Inputs.HostNameSslStateArgs
            {
                HostType = AzureNative.Web.HostType.Standard,
                Name = "kjdev-app-backend-eqhhguczfrh6gndg.westeurope-01.azurewebsites.net",
                SslState = AzureNative.Web.SslState.Disabled,
            },
            new AzureNative.Web.Inputs.HostNameSslStateArgs
            {
                HostType = AzureNative.Web.HostType.Standard,
                Name = "umbraco.kjeldsen.dev",
                SslState = AzureNative.Web.SslState.SniEnabled,
                Thumbprint = "AFF907E46235F4D96F1250ACC346CEAE86A02621",
            },
        },
        HostNamesDisabled = false,
        HttpsOnly = true,
        HyperV = false,
        Identity = new AzureNative.Web.Inputs.ManagedServiceIdentityArgs
        {
            Type = AzureNative.Web.ManagedServiceIdentityType.SystemAssigned,
        },
        IpMode = AzureNative.Web.IPMode.IPv4,
        IsXenon = false,
        KeyVaultReferenceIdentity = "SystemAssigned",
        Kind = "app,linux",
        Location = "West Europe",
        Name = "kjdev-app-backend",
        OutboundVnetRouting = new AzureNative.Web.Inputs.OutboundVnetRoutingArgs
        {
            AllTraffic = false,
            ApplicationTraffic = false,
            BackupRestoreTraffic = false,
            ContentShareTraffic = false,
            ImagePullTraffic = false,
        },
        PublicNetworkAccess = "Enabled",
        RedundancyMode = AzureNative.Web.RedundancyMode.None,
        Reserved = true,
        ResourceGroupName = resourceGroup.Name,
        ScmSiteAlsoStopped = false,
        ServerFarmId = kjdev_asp_backend.Id,
        SiteConfig = new AzureNative.Web.Inputs.SiteConfigArgs
        {
            AcrUseManagedIdentityCreds = false,
            AlwaysOn = false,
            AppCommandLine = "",
            AutoHealEnabled = false,
            DefaultDocuments = new[]
            {
                "Default.htm",
                "Default.html",
                "Default.asp",
                "index.htm",
                "index.html",
                "iisstart.htm",
                "default.aspx",
                "index.php",
                "hostingstart.html",
            },
            DetailedErrorLoggingEnabled = false,
            ElasticWebAppScaleLimit = 0,
            FtpsState = AzureNative.Web.FtpsState.FtpsOnly,
            FunctionsRuntimeScaleMonitoringEnabled = false,
            Http20Enabled = true,
            Http20ProxyFlag = 0,
            HttpLoggingEnabled = true,
            IpSecurityRestrictions = new[]
            {
                new AzureNative.Web.Inputs.IpSecurityRestrictionArgs
                {
                    Action = "Allow",
                    Description = "Allow all access",
                    IpAddress = "Any",
                    Name = "Allow all",
                    Priority = 2147483647,
                },
            },
            LinuxFxVersion = "DOTNETCORE|11.0",
            LoadBalancing = AzureNative.Web.SiteLoadBalancing.LeastRequests,
            LocalMySqlEnabled = false,
            LogsDirectorySizeLimit = 35,
            ManagedPipelineMode = AzureNative.Web.ManagedPipelineMode.Integrated,
            ManagedServiceIdentityId = 34056,
            MinTlsVersion = AzureNative.Web.SupportedTlsVersions.SupportedTlsVersions_1_2,
            MinimumElasticInstanceCount = 1,
            NetFrameworkVersion = "v4.0",
            NodeVersion = "",
            NumberOfWorkers = 1,
            PhpVersion = "",
            PowerShellVersion = "",
            PreWarmedInstanceCount = 0,
            PythonVersion = "",
            RemoteDebuggingEnabled = false,
            RemoteDebuggingVersion = "VS2022",
            RequestTracingEnabled = false,
            ScmIpSecurityRestrictions = new[]
            {
                new AzureNative.Web.Inputs.IpSecurityRestrictionArgs
                {
                    Action = "Allow",
                    Description = "Allow all access",
                    IpAddress = "Any",
                    Name = "Allow all",
                    Priority = 2147483647,
                },
            },
            ScmIpSecurityRestrictionsUseMain = false,
            ScmMinTlsVersion = AzureNative.Web.SupportedTlsVersions.SupportedTlsVersions_1_2,
            ScmType = AzureNative.Web.ScmType.VSTSRM,
            Use32BitWorkerProcess = true,
            VirtualApplications = new[]
            {
                new AzureNative.Web.Inputs.VirtualApplicationArgs
                {
                    PhysicalPath = "site\\wwwroot",
                    PreloadEnabled = false,
                    VirtualPath = "/",
                },
            },
            VnetName = "",
            VnetPrivatePortsCount = 0,
            VnetRouteAllEnabled = false,
            WebSocketsEnabled = false,
        },
        StorageAccountRequired = false,
        Tags = 
        {
            { "environment", "production" },
            { "project", "kjeldsen.dev" },
        },
    }, new CustomResourceOptions
    {
        Protect = true,
    });

        // The site's own hostnames, bound on 2026-12-14 when Cloudflare replaced Front Door and
        // started sending Host: kjeldsen.dev straight to this app. Ownership is proven by the
        // asuid TXT records in Cloudflare.cs. Created with the CLI; the ImportIds adopt them.
        foreach (var (name, hostName) in new[] { ("kjdev-app-frontend-host-apex", "kjeldsen.dev"), ("kjdev-app-frontend-host-www", "www.kjeldsen.dev") })
        {
            _ = new AzureNative.Web.WebAppHostNameBinding(name, new()
            {
                Name = kjdev_app_frontend.Name,
                HostName = hostName,
                HostNameType = AzureNative.Web.HostNameType.Verified,
                ResourceGroupName = resourceGroup.Name,
            }, new CustomResourceOptions
            {
                ImportId = $"/subscriptions/e544652d-b079-448d-b112-5e46db72c8f7/resourceGroups/kjdev-rg/providers/Microsoft.Web/sites/kjdev-app-frontend/hostNameBindings/{hostName}",
                Protect = true,
                DependsOn = { kjdev_app_frontend },
            });
        }

        return (kjdev_app_frontend, kjdev_app_backend);
    }
}
