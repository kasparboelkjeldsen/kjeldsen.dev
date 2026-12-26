# kjeldsen.dev infrastructure

Pulumi, in C#, against a **local file backend** — no Pulumi Cloud, no state stored in any service.

The stack was **adopted from infrastructure that already existed** using `pulumi import`, rather
than by recreating anything. Two things follow from that, and they shape the whole program:

- Every resource carries an explicit Azure name. Auto-naming is disabled in `Pulumi.yaml`, because
  a generated suffix would make Pulumi propose replacing a live resource.
- The target state is **`pulumi preview` reporting no changes**. That clean preview is the proof
  the code matches what is deployed, and it means `up` is a no-op rather than a gamble.

## Layout

| File | Contents |
|---|---|
| `Program.cs` | Entry point; calls each resource group |
| `Resources/Core.cs` | Resource group, Log Analytics, both Application Insights components |
| `Resources/Data.cs` | Storage account and container, SQL server and database, Key Vault |
| `Resources/Compute.cs` | App Service plans and the two web apps |
| `Resources/Dns.cs` | The Azure DNS `kjeldsen.dev` zone and its records - **not live** since 2026-12-14 |
| `Resources/Cloudflare.cs` | The live DNS records and zone settings, in Cloudflare |
| `Resources/FrontDoor.cs` | Front Door, in full |
| `Resources/Game.cs` | The Project Game at `tpg.kjeldsen.dev`: a Node web app on the backend's plan, with its own Front Door origin, custom domain, route and DNS records. Unprotected and removable as one file. **Not in state yet**, see below |

## The Project Game: pending import

The seven resources in `Resources/Game.cs` were created with the Azure CLI on 2026-11-27, because
the state passphrase was not available to the session that made them. Until they are imported,
`pulumi preview` shows seven creates and `pulumi up` would fail on resources that already exist.
Import them once (`$sub` is the subscription id from `Pulumi.dev.yaml`), then run `pulumi preview`
and bring `Game.cs` in line with whatever differences it reports - most likely the certificate
secret id on the custom domain and App Service defaults on the web app:

```powershell
$rg  = "/subscriptions/$sub/resourceGroups/kjdev-rg/providers"
$afd = "$rg/Microsoft.Cdn/profiles/kjdev-fd"
$dns = "$rg/Microsoft.Network/dnsZones/kjeldsen.dev"

pulumi import azure-native:web:WebApp          kjdev-app-tpg        "$rg/Microsoft.Web/sites/kjdev-app-tpg"
pulumi import azure-native:cdn:AFDOriginGroup  og-tpg               "$afd/originGroups/tpg"
pulumi import azure-native:cdn:AFDOrigin       origin-tpg           "$afd/originGroups/tpg/origins/tpg"
pulumi import azure-native:cdn:AFDCustomDomain domain-tpg           "$afd/customDomains/tpg-kjeldsen-dev"
pulumi import azure-native:cdn:Route           route-tpg            "$afd/afdEndpoints/kjeldsen-dev/routes/tpg"
pulumi import azure-native:dns:RecordSet       dns-dnsauth-tpg-txt  "$dns/TXT/_dnsauth.tpg"
pulumi import azure-native:dns:RecordSet       dns-tpg-cname        "$dns/CNAME/tpg"
```

The app's settings (`HOST_KEY`, `SCREEN_KEY`, `PARTY_AT`, `DATA_DIR` and friends) were set with
`az webapp config appsettings set` and are not declared in code, like the other apps' settings.

## Cloudflare (since 2026-12-14)

The domain is delegated to Cloudflare (Free plan), and Cloudflare's proxy replaced Front Door for
`kjeldsen.dev`, `www` and `tpg`. It's cheaper, and on 2026-12-14 Front Door had started answering
502 on its cached paths (`/_nuxt`, `/api/media`), and changing its route and rule didn't help.

- The proxied hostnames are CNAMEs straight to the App Services. Each app has the hostname bound
  (`WebAppHostNameBinding` in `Compute.cs` for the frontend; the tpg app is not in this stack),
  verified by `asuid` TXT records. SSL mode is `full`, not strict: the origin presents the
  `*.azurewebsites.net` certificate.
- `umbraco.kjeldsen.dev` is DNS-only, straight to the backend, as before.
- ARR affinity is off on the frontend. The `ARRAffinity` cookie on every response stopped
  Cloudflare caching anything.
- The records were created by hand, so each resource carries an `ImportId`, and the first `up`
  adopts it. Drop the `ImportId`s once that has run. The zone itself is addressed by id
  (`Cloudflare.ZoneId`), not managed.

The provider needs the API token in stack config. It lives in Key Vault as `cloudflare-api-token`:

```powershell
pulumi config set --secret cloudflare:apiToken (az keyvault secret show --vault-name kjdevkv --name cloudflare-api-token --query value -o tsv)
```

Front Door (below) still exists: `tpgame.live` is on it, and so are the old custom domains. Its
`content` route has caching off and `noContentCache` lost two of its three conditions in the same
incident. The code says so.

## Front Door

Previously only the *profile* was code; everything below it was created by hand in the portal.
All of it is now managed: the endpoint, both origin groups, both origins, both routes, all three
custom domains, the `cacheRules` rule set with its `noContentCache` rule, the `BlockWeirdTraffic`
security policy and the `block` WAF policy.

## Running it

Requires the Pulumi CLI and an `az login` session. The CLI is installed per-user at
`%LOCALAPPDATA%\Pulumi` and is on the user PATH.

```powershell
$env:PULUMI_BACKEND_URL = "file://C:/Users/<you>/AppData/Local/pulumi-state/kjeldsen.dev"
$env:PULUMI_CONFIG_PASSPHRASE = "<passphrase>"

pulumi stack select dev
pulumi preview
```

**State lives outside this repository**, at `%LOCALAPPDATA%\pulumi-state\kjeldsen.dev`. That is
deliberate: this repo is public, and Pulumi state carries resource outputs including secrets. Back
that directory up — it is the only copy, which is the trade-off for not using a hosted backend.

Secrets in state are encrypted with a passphrase (`PULUMI_CONFIG_PASSPHRASE`). Lose it and the
encrypted values in state are unrecoverable. If you would rather not keep a passphrase around,
`pulumi stack change-secrets-provider azurekeyvault://kjdevkv.vault.azure.net/keys/<key>` moves
encryption to the existing Key Vault.

## Cross-references, and where they stop

Resources reference each other rather than repeating literals: `resourceGroup.Name`, the origins
take the web apps' `DefaultHostName`, the web apps take their plan's `Id`, and so on. That is the
point of using Pulumi over an ARM template - a real dependency graph.

Nine nested `ResourceReference` ids are the exception and stay as literals: route to origin group,
route to custom domain, route to rule set, and the security policy's domains and WAF policy. Azure
returns those nested ids with lowercased path segments (`origingroups`, `customdomains`) while a
resource's `.Id` output is canonical (`originGroups`, `customDomains`). ARM ids are case-insensitive
so the two are equivalent, but Pulumi string-diffs them, and writing the canonical form back would
produce a *perpetual* diff because Azure keeps returning its own casing. `DependsOn` carries the
dependency instead, so the graph is still correct.

The three `secrets/0--<guid>` ids on the custom domains and the `SQL_Default` maintenance
configuration are Azure-managed resources this stack does not create, so they stay literal too.

## Things deliberately not authored here

Two values are adopted rather than generated, because authoring them would damage production:

- **SQL admin password.** The previous TypeScript program created it with `RandomPassword`, so any
  run against fresh state would have rotated the live credential and broken the site.
- **`UmbracoPrimaryStorageKey`.** That program wrote the literal string
  `"<fetch manually if needed>"` into Key Vault, which would overwrite the real key.

Key Vault *secrets* are not managed by this stack at all for the same reason — the values in the
vault are live and several are consumed at boot by the backend.

## Known drift worth fixing

Two Front Door custom domains are not in a healthy validation state:

- `umbraco.kjeldsen.dev` — `TimedOut`
- `kjeldsen.dev` (apex) — `PendingRevalidation`

These are managed certificates and revalidate via the `_dnsauth` TXT records, which are in the zone
and now managed here. If revalidation lapses for good, TLS on those hostnames eventually breaks.
