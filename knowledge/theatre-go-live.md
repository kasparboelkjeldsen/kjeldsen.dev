# Putting the paper theatre live

Three releases, in this order. Each one is a push to `main`, which the pipeline builds and deploys. Each can stay as it is
for as long as you like before the next, and each has its own way back.

| | What visitors get | Deploys | Touches the database |
|---|---|---|---|
| **1. Fixes** | Today's design, with three faults gone | Frontend | No |
| **2. The theatre** | The new design, the show, the redrawn drawings | Frontend | No |
| **3. The CMS** | Nothing. You get the new blocks and a preview that matches | Backend | Yes, it only adds |

The releases are ready as branches in `C:\code\kjeldsen.dev-theatre`: `live/1-fixes`, `live/2-theatre` and `live/3-cms`, each
on top of the one before, the first on top of GitHub's `main` as of 22 December 2026 (`4b471ca`).

**Push from that folder, not from `C:\code\kjeldsen.dev`.** On 26 December that clone was eight commits behind GitHub and had
uncommitted changes in `kjeldsen.infra`.

## Before each push

1. GitHub's `main` must still be what the branch stands on, or the push is refused. This shows it:

   ```powershell
   git ls-remote https://github.com/kasparboelkjeldsen/kjeldsen.dev.git refs/heads/main
   ```

2. Not on a day a post goes out. A first publish is announced in the community, and that is when people come.

No new app settings are needed, and there is no cache to empty: Cloudflare does not keep the pages, and the frontend's own
cache is gone when it restarts.

## Release 1: the fixes

These faults are on the live site today:

- **Not-found pages are noise.** Every 404 is compressed twice and shows a page of random characters.
- **Campaign links stick.** The first reader's `?utm_source=...` or click id is saved with the page and shows up in the
  address bar of everyone after them for up to an hour, in place of their own.
- **The feed** has no pictures for the four newest posts, and answers 404 to a HEAD request.

```powershell
git -C C:\code\kjeldsen.dev-theatre push https://github.com/kasparboelkjeldsen/kjeldsen.dev.git live/1-fixes:main
```

Check when the pipeline is done:

- https://www.kjeldsen.dev/nope/ is a page you can read.
- Open `/umbraco-packages/?utm_source=test`, then `/umbraco-packages/` in a private window. The second has no `?utm_source`.
- https://www.kjeldsen.dev/feed.xml has eight `<media:content>` lines.

**Way back:** `git revert 4b471ca..live/1-fixes` and push. Nothing else to undo.

## Release 2: the theatre

**First a dress rehearsal with the real content.** Everything so far ran on a saved copy of the public pages. This runs the
new site on your own machine against the live CMS, with the keys you already have in `C:\code\kjeldsen.dev`. Nothing is copied,
and your visits are not counted:

```powershell
cd C:\code\kjeldsen.dev-theatre\kjeldsen.frontend
$env:CMSHOST = 'https://umbraco.kjeldsen.dev'
$env:ENGAGE_ENABLED = 'false'
node node_modules/nuxt/bin/nuxt.mjs dev --dotenv C:\code\kjeldsen.dev\kjeldsen.frontend\.env --port 3200 --no-fork
```

Then http://localhost:3200. It only reads, with one exception: **a vote in Human Vote is a real vote.** Click through the front page,
the blog, all eight posts, `/umbraco-packages/`, `/hotels/` and your writer page, in a narrow window as well. `/prop-room/` is not
there: it exists only in the saved copy.

```powershell
git -C C:\code\kjeldsen.dev-theatre push https://github.com/kasparboelkjeldsen/kjeldsen.dev.git live/2-theatre:main
```

Check:

- The same pages once more. The pipeline's last stage has already fetched them all, so they should be quick.
- Preview on a draft in the backoffice.
- Ring the bell on the front page and sit through the show, with sound.
- One vote in Human Vote, if you want one of your own in there anyway.
- Engage registers your visit, and Application Insights has no new errors.

Until release 3 the editor in the backoffice shows blocks in the new markup with the old stylesheet. It looks wrong and
harms nothing. Do release 3 the same day, or do not edit posts in between.

**Way back:** `git revert` the one commit and push. That gives release 1's site again, exactly. No content was touched: old
pages are turned into the new blocks as they are read (`server/utils/recast.ts`), and nothing is written back.

If the design is fine but a page has been taken apart wrongly, set the app setting `RECAST=0` on `kjdev-app-frontend`. Every page
then shows its own blocks, in the new design. That takes a restart, not a deploy.

## Release 3: the CMS

At the next start the backend adds eleven blocks, four lists to choose from, their places in the grid and a *Poster* field on
blog posts (`code/theatre/TheatreBlocksMigration.cs`). It runs once and changes nothing that is there. The release also brings the
preview's stylesheet and the new prompts for drawings and charts.

**First:**

1. Export the database to `C:\code\kjeldsen.dev-archive\db-backups`. The command is in
   [umbraco-19-upgrade.md](umbraco-19-upgrade.md#rehearsal-on-a-copy-of-production).
2. Import the same file into LocalDB and start this release there once with the `LocalDb` profile. **Not with the
   ordinary profile: that one uses the live database, and starting it is the release.** Check in the log which server it
   connected to, then that the blocks are in the grid and an old post opens and saves.

```powershell
git -C C:\code\kjeldsen.dev-theatre push https://github.com/kasparboelkjeldsen/kjeldsen.dev.git live/3-cms:main
```

The backoffice is away while the backend deploys. In December the whole pipeline took about 20 minutes. Lists from the CMS are empty for
two or three minutes after it starts, until the search index is rebuilt. The site serves what it remembers meanwhile
and never saves an empty list.

Check:

- The backend's log has no error lines, and the feed still has eight posts.
- A post in the backoffice: the preview of its blocks looks like the site, and *Add content* offers the new ones.
- Make a draft with an Act Block, save it, press Preview, delete it. **Do not publish it.**

**Way back:** revert the commit and push. The new types stay in the database, unused, and do no harm. Restoring the backup
is for the case where the migration itself went wrong, and loses whatever was saved after the export.

## Afterwards, whenever you like

- **The twelve animated drawings.** The site shows redrawn ones, but the media items still hold the originals, so the backoffice
  and the pictures used when a post is shared show the old style. To make one permanent, paste its `svg` and `script` from
  `server/utils/drawings.ts` into the media item, save, and republish the pages that have it in a block. That does not
  call the model.
- **Old posts, one at a time.** When a post is being edited anyway: build its theatre blocks for real, delete the old
  ones, look at it with Preview, publish, and remove its recipe from `server/utils/recipes.ts`. When that file is empty, `recast.ts` can go
  too. The *Poster* field replaces the post's line in `POSTERS`.
- **Types.** `npm run gen` types the new blocks, and `types/theatre.ts` can become re-exports.

From the first post published with the new blocks there is no simple way back to the old design: it does not
know those blocks and shows nothing in their place.

## What has been tried, and what has not

Tried on 26 December 2026, on a fresh clone of GitHub's `main`:

- Releases 1 and 2: `npm ci`, build and type check, as in the pipeline. Release 3: the backend builds.
- The dress rehearsal's command, with stand-in keys and a stand-in CMS: it only sent GETs, and nothing to Engage.
- Release 1 in the old design: fifteen addresses with and without campaign tags, the 404 page, the feed.
- Release 2 gives the same pages as the copy it was cut from, all eight posts included, and the show runs.
- Live content has not changed since the saved copy was taken.
- Undoing each release, also release 2 after release 3. No conflicts, and the code is back to exactly what it was.

Tried earlier: the migration on a throwaway Umbraco 19.0.0 filled from this repository's uSync files. It added exactly the above,
and all eleven blocks came back through the Delivery API as the frontend expects them.

Not tried, because it needs your keys or the real thing:

- The theatre against the real CMS (the dress rehearsal), and the migration on a copy of the real database.
- The block preview in the backoffice.
- Engage's segments and voting against the real backend.
- The new drawing prompt through Umbraco.AI.
- The pipeline itself. How long the site is away while the frontend restarts has not been measured.

The saved copy of the content (`snapshot/content`, `children`, `media`) is not in the releases. `snapshot/fetch.mjs` is, and
makes a new one.
