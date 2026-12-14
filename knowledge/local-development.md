# Running the backend locally

**Since 2026-10-02 a local run uses the production Azure SQL database.** This is a one-person blog
and the owner chose one environment over the ceremony of two: `appsettings.Development.json` no
longer overrides the connection string, so `AddSecrets()` pulls the Azure SQL connection string
from Key Vault exactly as production does. Media, delivery keys, licences and App Insights come
from Key Vault and Azure Blob as before.

```bash
dotnet run --project kjeldsen.backend
```

Two consequences worth keeping in mind:

- **Unattended upgrades run against the shared database.** Bumping a package locally and booting
  migrates production's schema before production has the code. The owner accepts that for this
  site; if production misbehaves after a local boot, that is the first suspect, and pushing the
  bump is the fix.
- **The CMS's cache purge goes to `Nuxt:Host`**, which is `localhost:3000` locally. Publishing
  from the local backoffice therefore purges the local frontend, not the live one, and the live
  pages stay stale until their hour's TTL runs out or something publishes from production.

- **A page created and published through the Management API from the local server was invisible
  to production** (delivery API 404 by path *and* by id, even after a restart) because no rows
  were written to `umbracoDocumentUrl` for it - local served it from the in-memory URL cache the
  publish had filled, production builds that cache from the table at boot. Re-saving the page
  (a rename to the same name) and publishing again wrote the rows and production picked it up
  within a minute. Seen 2026-10-02 with a page created via the MCP's `create-document`; pages
  edited through the backoffice have not shown it. Check the table before blaming the deploy.
  Do that re-save and publish only as the real launch: the site is on Umbraco's community blog
  list, so a post's first publish is announced on Umbraco's Discord and elsewhere.

- **Umbraco.AI's connection secret does not decrypt locally** (Data Protection keys are per
  server). `Program.cs` calls `AddDevelopmentAiKey()`, which in Development swaps in
  `Umbraco:AI:DevelopmentApiKey` from user secrets for any protected value this machine cannot
  read. Set it once with `dotnet user-secrets set "Umbraco:AI:DevelopmentApiKey" "<key>" --project kjeldsen.backend`
  and local saves of generated graphics and charts call Anthropic for real (and bill that key).

**Without switching your own `az` login.** `DefaultAzureCredential` falls through to the Azure
CLI, which uses whatever subscription `az` has selected. To run the site while `az` stays on
another job's subscription, give the backend a config folder of its own: copy `azureProfile.json`,
`msal_token_cache.bin`, `clouds.config` and `config` from `%USERPROFILE%\.azure` to
`%USERPROFILE%\.azure-kjeldsen-dev`, run `az account set --subscription kjeldsen.dev` with
`AZURE_CONFIG_DIR` pointing there, and start the backend with the same variable set
(`cmd /c "set AZURE_CONFIG_DIR=%USERPROFILE%\.azure-kjeldsen-dev&& dotnet run --project kjeldsen.backend"`).
The default `az` login is untouched. Re-copy when that login's tokens expire.

The SQL server's firewall must allow the machine's IP (`az sql server firewall-rule create`), and
`DefaultAzureCredential` skips managed identity in Development because the IMDS probe on a
laptop fails hard instead of falling through to the Azure CLI login (`SecretsExtension.cs`).

## A throwaway database on LocalDB

For anything that should not touch production - a CMS upgrade above all - run against a copy on
LocalDB:

```bash
dotnet run --project kjeldsen.backend --launch-profile LocalDb
```

The profile sets `Azure__UseKeyVaultDatabase=false`, so `AddSecrets()` leaves the connection
string alone, and points at a database called `kjeldsendev` on `(localdb)\MSSQLLocalDB` with
Integrated Security (no credential in the repository). Everything else still comes from Key Vault
and blob storage: media, delivery keys, licences.

Fill that database with a copy of production rather than starting blank;
[umbraco-19-upgrade.md](umbraco-19-upgrade.md#rehearsal-on-a-copy-of-production) has the
`sqlpackage` export and import. A copy has the real content, the real document types and the API
users, so what boots is what production will be. LocalDB ships with Visual Studio and the SQL
Server client tooling and needs no administrator rights.

> Keep the profile name free of spaces and brackets. A profile called `Umbraco.Web.UI (SQL Server)`
> silently fails to match on some shells, and the app then falls back to the default profile - that
> is, to the production database - while looking like it started correctly. Check the boot log for
> the server name before trusting it.

Two things about LocalDB itself:

- It is SQL Server Express, which supports columnstore indexes, yet
  `SERVERPROPERTY('IsColumnstoreIndexSupported')` returns **NULL** there. The
  `EngageExtensions:NoColumnStore` probe treats anything other than `1` as unsupported. That only
  matters for a fresh Engage install; a copy of production has no columnstore indexes to begin
  with, because the production tier (Standard S0) cannot have them.
- Clear `umbraco/Data/TEMP` when switching between databases. It holds the published-content
  cache and the search index files of the previous one, and they are read as if they still
  applied.

SQLite is no longer an option. Engage needed a translation layer to install on it, and that layer
was removed in the move to Umbraco 19 (it is in the archive on the owner's machine,
`C:\code\kjeldsen.dev-archive\engage-on-sqlite`).

## Backoffice assets after an upgrade

Umbraco and Engage ship their backoffice as ES modules under `/App_Plugins`, served from the package
with cache headers and loaded by URL. After a major upgrade the browser will happily keep serving the
*previous* version's modules on the same origin, which shows up as extensions failing to register —
missing exports, sections that never appear — while the server is serving entirely correct files.

Clear site data for `localhost:44375` before concluding anything is broken. Verifying with
`fetch(url, {cache: 'reload'})` tells you what the server actually sent, as opposed to what the
module loader used.
