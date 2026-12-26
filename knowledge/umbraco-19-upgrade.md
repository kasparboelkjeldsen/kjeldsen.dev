# Umbraco 18 → 19 upgrade

Done on the `v19` branch in December 2026, after The Project Game had been played. Rehearsed first
on a copy of the production database on LocalDB (see [Rehearsal](#rehearsal-on-a-copy-of-production)),
which is where the one real problem showed up.

Umbraco 19 targets **.NET 11** (`net11.0`), so the build agent and the App Service runtime move
with it. The frontend's Node went from 22 to 24 at the same time.

## Package matrix

| Package | From | To |
|---|---|---|
| Umbraco.Cms | 18.x (floating) | 19.0.0 |
| Umbraco.Engage, Umbraco.Engage.Headless | 18.2.0 | 19.0.0 |
| Umbraco.AI, Umbraco.AI.Anthropic | floating | 19.0.0 |
| uSync | floating | 19.0.1 |
| Umbraco.StorageProviders.AzureBlob (+ ImageSharp) | 18.0.0 | 19.0.0 |
| kraftvaerk.umbraco.blockfilter | 1.6.0 | 1.7.0 |
| Kraftvaerk.Umbraco.Headless.BlockPreview | 1.5.1 | 1.6.0 |
| Kraftvaerk.Umbraco.Headless.CacheKeys | 1.2.0 | 1.3.0 |
| Kraftvaerk.Umbraco.Headless.Preview | 1.2.0 | 1.3.0 |
| SkiaSharp.NativeAssets.Linux.NoDependencies | 4.148.0 | 4.151.1 |
| Svg.Skia | 5.2.3 | 5.2.5 |

Every `Version="*"` in the project file is now a pinned version. A floating reference means the
build agent can pick up a new major on an ordinary push, and with a shared database that is a
schema migration nobody asked for.

`SkiaSharp.NativeAssets.Linux.NoDependencies` has to match the SkiaSharp version Svg.Skia brings
in; bump the two together.

`Microsoft.Bcl.Cryptography` is referenced directly at 11.0.1 only to lift a vulnerable transitive
10.0.2 (GHSA-jhxf-6qff-p2jg) that comes in through Umbraco's own graph. Drop the reference when
Umbraco's graph is past it.

`Serilog.Sinks.ApplicationInsights` still warns `NU1608` (it wants Application Insights < 3). Known
and harmless; see [application-insights-3.md](application-insights-3.md).

Frontend: Nuxt 4.7, Vue 3.5.47, vue-router 5.7, shiki 4.6.1. **TypeScript stays on 6**: `vue-tsc`
3.4 crashes on TypeScript 7 (`ERR_PACKAGE_PATH_NOT_EXPORTED ./lib/tsc`).

## Code changes 19 required

- **Engage split its composer.** `UmbracoEngageApplicationComposer` in
  `Umbraco.Engage.Common.Composing` is gone; there is one composer per layer now. Anything that
  must register after Engage's web layer uses `[ComposeAfter(typeof(UmbracoEngageWebComposer))]`
  from `Umbraco.Engage.Web`.
- **`IPersonalizationSegmentNameProvider` no longer exists.** It was injected but unused in the
  custom pageview controller.
- **`IDatabaseFactory` gained `CreateDatabaseAsync`.** Only the Engage-on-SQLite translation layer
  implemented that interface, and that layer was removed instead of ported (see below).

Nothing else needed touching. Umbraco 19 migrates several data types on its own (labels to
`Umbraco.Label.*`, single media pickers to `Umbraco.MediaPicker.Single`, dropdowns to
`Umbraco.DropDown.Single`); none of that changed the Delivery API's output. Compared item by item
against production on 18, the only differences are `updateDate` precision (three fractional digits
instead of seven) and more entries in `cacheKeys` from CacheKeys 1.3.

## The trap: the new search index drops the whole site

Umbraco 19 has a new search stack (`Umbraco.Cms.Search.*`) with its own table,
`umbracoIndexDocument`. The Delivery API's list queries (children, filters, the blog listing, the
feed) are answered from it. Fetching one item by path or id does not use it.

After the upgrade the index held the fourteen Project Game pages and nothing else. The home page
was missing, and with it everything below it, so the blog listing was empty while every single
page still rendered.

The cause is in `PublishedContentChangeStrategy.RoutablePublishedVariations`. For a document whose
type has any segment-varying property it works out the variations to index per published culture,
by collecting the segments of the property values **whose culture equals that culture**. The home
page's type varies by culture and segment, but its `grid` property varied by segment only, so its
values carry no culture. No value matched any culture, the document got zero variations, and a
document with zero variations is not indexed — nor are its descendants.

The workaround is to make the property vary the way its type does: `homePage.grid` is now
`CultureAndSegment` (`uSync/v19/ContentTypes/homepage.config`). Umbraco moves the existing values
to the default language when the variation changes, and the next index rebuild has all 29
published documents. It is reported in [upstream-findings.md](upstream-findings.md).

The check for the next upgrade is one request: the Delivery API's content listing with
`take=100` must return as many items as there are published documents.

### The index rebuild window

The Examine files live in `umbraco/Data/TEMP`, and the pipeline deploys with `--clean true`, so
every backend deploy starts without them. `IndexRebuildJob` rebuilds a missing index **two minutes
after boot**. In that window list queries return nothing.

The frontend caches what it gets for an hour, so an empty blog list fetched in the window would
stay for an hour. It no longer remembers an empty children list anywhere: not in the query cache,
not in the output cache (the page is rendered but not stored), and an empty feed goes out
`no-store`. The pipeline's warm-up stage waits for the feed to list posts before it crawls.

**Half an index.** On 2026-12-26 the CMS restarted a second time four minutes after a deploy seemed done, while pages were being
published, and `Umb_PublishedContent` was left with a file missing. Every list query then answered 500, so did
*Rebuild index* in the backoffice, and the rebuild job only looks for indexes that are not there. `SearchIndexExtension` now removes a
damaged index at start, so a restart of the app is enough. Leave publishing until the pipeline is finished.

## What was removed along the way

Archived to `C:\code\kjeldsen.dev-archive` on the owner's machine (not in the repository), with a
README there saying what each folder is and which commit it came from:

- The Engage-on-SQLite translation layer, its note and the old local SQLite databases. Local runs
  have used the production database since October, so nothing reached that code.
- The murder mystery (`MurderController`, `HeartbeatController`, the freeze middleware, the
  who-did-it migration) from the V1 site.
- `DevController`, `SlugController`, the bot-visitor extractor and V1's three pageview actions
  (`sneaky-segment-check`, `rules`, `scores`).
- `kjeldsen.experiment`, the scratch Umbraco 17 project and the one-off scripts kept in it.
- Eight document types nothing used (`animal`, `zooHomepage`, `card`, `cardBlock`,
  `funTimeWebEkg`, `funTimeWebMurderBlock`, `imageBlockPersonalized`, `testBlock`) and the `Card`
  template, deleted from the CMS and from the grid's allowed blocks.

Removed without an archive copy, because git has them and nothing was lost: Razor views and
generated models (the site is headless; ModelsBuilder is off), `uSync/v17`, the backend's copy of
the fonts, and the `StackExchange.Redis` and `Azure.ResourceManager.Cdn` packages, which no code
used.

Kept on purpose: The Project Game. Its two endpoints (`/api/tpg/import`, `/api/tpg/signups`),
its export in `uSync/tpg`, its two document types and its fourteen pages are all still here, and
both endpoints were checked on 19 (the import brought back 17 items with no failures).

## Rehearsal on a copy of production

Local runs share the production database, so "boot it and see" migrates production. To rehearse
on a copy instead:

```powershell
# sqlpackage is a dotnet tool; on this machine it needs to roll forward to the installed runtime
$env:DOTNET_ROLL_FORWARD = 'LatestMajor'
dotnet tool install -g microsoft.sqlpackage

# export production (connection string from Key Vault, never on the command line history)
sqlpackage /Action:Export /SourceConnectionString:"$conn" /TargetFile:prod.bacpac

# import into LocalDB
sqlpackage /Action:Import /SourceFile:prod.bacpac `
  /TargetConnectionString:"Server=(localdb)\MSSQLLocalDB;Database=kjeldsendev;Integrated Security=true;TrustServerCertificate=True"
```

Then boot the backend with the `LocalDb` launch profile, which sets
`Azure__UseKeyVaultDatabase=false` and points at that database. The export is under 2 MB and takes
two and a half minutes; the unattended upgrade of the copy took ten seconds.

The same export is the backup. The one taken before this upgrade is in
`C:\code\kjeldsen.dev-archive\db-backups`.

To change one document type on a database before its first boot on new code, point uSync at a
folder with just that file:

```powershell
$env:uSync__Settings__RootFolder = 'uSync/hotfix/'
$env:uSync__Settings__Folders__0 = 'uSync/hotfix/'
$env:uSync__Settings__ImportAtStartup = 'Settings'
```

The folder holds a copy of `usync.config` and the files to import, in the usual subfolders
(`uSync/hotfix/ContentTypes/homepage.config`). That is how the `grid` change reached the database
without the backoffice. Deletions travel the same way, as uSync's own marker files:

```xml
<Empty Key="58867375-6273-44b6-91f3-8c013070a41f" Alias="animal" Change="Delete" />
```

Before importing a data type this way, compare its configuration in the database with the file.
The export is only written by saves made from a local run, so a change made in the production
backoffice is not in it and the import would undo it.

**The startup import is skipped on a database shared with the live site.** A local instance that
joins a database the production instance is already registered on boots as a `Subscriber`, and
uSync logs "This is a Subscriber server in a load balanced setup - uSync will not run the startup
import". It worked in the rehearsal only because the copy had one server. On the shared database
the same folder went in by calling uSync directly: `ISyncService.StartupImportAsync` with the
folder, which is what `/api/tpg/import` does. For the rollout the folder constant in
`ProjectGameSyncController` was pointed at `uSync/hotfix/` in an uncommitted local build and the
endpoint called once.

## The production rollout, 14 December 2026

In this order, about 40 minutes end to end:

1. Fresh export of the production database to `C:\code\kjeldsen.dev-archive\db-backups` (37 s).
2. Local boot of the 19 build against the production database. The unattended upgrade ran as a
   background service after "Application started" and took about 30 seconds: core, Umbraco.AI,
   Engage (18 constraints renamed, 29 redundant indexes dropped) and uSync plans.
3. The one-off import (see above): `homePage.grid` to culture and segment, the grid data type
   down to 14 blocks, eight document types and the `Card` template deleted. Afterwards 26 document
   types, 31 documents, 29 published, the same counts as before for content.
4. Local Examine folder deleted and the backend booted again: the listing returned 29 and the blog
   6, so the fix holds on the real data. The index built on the first boot, before the fix, held
   15 documents; a variation change does not reindex by itself.
5. Push to `main`, then `az webapp config set --linux-fx-version` on both apps
   (`DOTNETCORE|11.0`, `NODE|24-lts`) while the pipeline was still building. The old backend was
   down from that moment until the deploy landed, about 20 minutes; the frontend kept answering
   from its caches for most of it.
6. Backend deploy finished 05:35 UTC; the listing was empty until 05:38 while the index rebuilt,
   then 29. Feed 6 items, pages 200, backoffice 200, no error lines in the backend's log.

## Checks that were run

- Unattended upgrade of the copy: Umbraco core, Umbraco.AI, Engage and uSync migration plans all
  complete, no error lines, still no columnstore indexes (the Harmony patch only matters for a
  fresh Engage install; the tier is still Standard S0).
- Delivery API: all 29 published items compared structurally against production on 18.
- Frontend: typecheck and build clean against regenerated clients; every page's rendered text
  compared against production and identical, apart from the cache-key example block, which
  lists the extra keys.
