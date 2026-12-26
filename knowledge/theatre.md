# The paper theatre

The design of the frontend since the branch `paper-theatre`: a paper theatre in evening blue, with the
hotel's cat as its least enthusiastic actor. This note says how the pieces fit, how pages from before it are
shown in it, and how to put it live.

## Looking at it without the CMS

```powershell
cd C:\code\kjeldsen.dev-theatre\kjeldsen.frontend
node node_modules/nuxt/bin/nuxt.mjs dev --port 3100 --host 127.0.0.1 --no-fork
```

Or the built site, which is quicker to click around in: `npm run build`, then

```powershell
$env:PORT=3100; $env:HOST='127.0.0.1'; node --env-file=.env .output/server/index.mjs
```

`CONTENT_SNAPSHOT=1` in `.env` makes the server read `snapshot/` (the public content of www.kjeldsen.dev, as it
was when `snapshot/fetch.mjs` last ran) and never ask a CMS for anything. Votes go nowhere. Without the variable
the frontend talks to `CMSHOST` like it always did. `/prop-room/` is only in the snapshot: one of every new block.

## The pieces

| Where | What |
|---|---|
| `app/assets/css/main.css` | The palette (`@theme`), base type, header, footer, outline, buttons |
| `app/assets/css/theatre.css` | The two stages, the wall of playbills, the curtain at the end of a post |
| `app/assets/css/blocks.css`, `blocks-theatre.css` | The blocks from before, and the eleven new ones |
| `app/theatre/figures.ts`, `stage.ts` | All drawings, as inline SVG: figures for blocks, scenery for the big stage |
| `app/components/theatre/` | `TheStage` (home, 404), `StageFrame` (its curtains and columns), `SmallStage` (posts), `WallHead` (other pages), `CurtainCall`, `PaperFigure`, `TheShow` and `ShowHost` |
| `app/theatre/show/` | The show, below: `script.ts` what is said, `play.ts` what happens, `cast.ts` and `art.ts` who and what, `sound.ts` |
| `app/components/chrome/PageChrome.vue`, `content/PageHero.vue`, `content/PageBody.vue` | A page: its hero, then its blocks |
| `server/utils/recast.ts`, `recipes.ts` | Old posts in new blocks, below |
| `server/utils/code-theme.ts`, `shared/visio.ts`, `shared/echarts.ts` | The palette for code and charts |

**Surfaces.** Colours are roles (`--color-fg`, `--color-accent`, `--color-surface` and so on), and a surface
says what they are: `.on-house` is the dark room, `.on-paper` the page, `.on-card` coloured paper. A block never asks
where it is. House lights (`html.lights-down`, the lamp in the header, kept in `localStorage`) only change what
`.on-paper` means.

**Fonts.** Gloock for display, Libre Caslon Text for everything else, JetBrains Mono for code. Gloock has one
weight: never ask for bold, the browser smears it.

## The show

Ring the bell on the home page and the cast plays how a page gets to the reader: Cloudflare at the door, Azure, a
headless coat called Umbraco 19 that gets Nuxt 4 for a head, Engage in the box with opera glasses, and then the back
of the set, which is this repository. A bit over a minute.

**Starting it.** Any link to `#show`, in a page, a block or a rich text, or `useShow().open()`. `ShowHost` in the layout
listens. `https://www.kjeldsen.dev/#show` opens straight on it. It plays in a dialog with a stage of its own, so the home
page can change completely and only has to keep something that links to it. Nothing of it is loaded before somebody
asks (about 25 KB and gsap).

**Changing it.** The lines are plain text with a time, in `script.ts`; changing the words is safe. The moves are in
`play.ts`, by the second, one act after the other. The whole thing is one gsap timeline, a function of the time, which
is why it can be paused, stepped by line and wound back. On the dev server `__show.seek(31.5)` in the console shows that
moment.

**Everybody gets it.** The lines are real text in a live region. Space pauses, the arrow keys go a line forward or back,
Escape leaves and puts the focus back on the bell. With reduced motion nothing moves: each line is a still of the same
stage, and the reader turns the page. Sound is off until it is turned on; it is synthesised, there are no files. On a phone
the cast moves closer together (`spread` in `play.ts`).

**Keep it true.** It says Umbraco 19, Nuxt 4, two small servers, Cloudflare, and names three folders. When one of
those changes, so does the play.

**Layers.** Every piece is a layer of its own, always (`will-change` on both its elements), with its shadow painted into the
drawing. `theatre/show/offstage.ts` switches off whatever nobody can see. Without that the show was 127 layers and close to a
gigabyte on a phone, and Chrome on Android flickered from the Engage scene on. Do not put a `filter` on something that moves, and
do not animate a part inside a large drawing: make it a piece, like the sails on the hills. While the show is up the page
behind it is hidden, but its `<pattern>`s are not: both stages use the same ids.

## A page is its hero and its blocks

What is in Umbraco is what the page shows. The top is one block in the page's *Hero* field, the rest is the grid, and no code
knows a page by its name or path. The blocks are in [blocks.md](blocks.md).

| Page type | Hero left empty | Also on it |
|---|---|---|
| Home, content page, blog, writers | The page's name on a Wall Hero | |
| Blog post | A small stage from its own title, description and list image | Date, writer, reading time, outline, curtain call |
| Writer | Its own head: the portrait and the name | |

- **Posts under a page** are a Posts Block, on the front page and on the blog itself. Take it away and there is no list.
- **The footer** is on the home page's *Site* tab: *Footer links* come after the navigation's, *Footer text* after the year.
- **What search engines get** is the SEO tab. Without a description there, it is the first words of the hero.
- *Background* is not shown any more. The field is still there, and so are the pictures in it.

## Old posts in new blocks

Eight posts were written before the theatre, in headings, rich text and spotlights. `recastContent` makes theatre blocks of
some of those as they come out of the Delivery API, by the recipe for that path in `recipes.ts`. A step names a block by its key,
takes the words from it, and is skipped when the block is gone or of another type.

This is on its way out. Each of the eight has a draft with the real blocks, saved 2026-12-26. Once such a draft is published its
recipe finds nothing to do and can be deleted, with its line in `POSTERS`; when all are, `recast.ts` and `recipes.ts` go too.
`RECAST=0` in the environment shows the site without any of it. A new post never needs a recipe.

## Putting it live

The steps, the checks and the way back for each are in [theatre-go-live.md](theatre-go-live.md). In short: the fixes, then the
frontend, then the CMS. The frontend and the CMS changes do not depend on each other, and old content is never touched.

## Taking the snapshot out

The snapshot is for working on the design, and does nothing unless `CONTENT_SNAPSHOT` is set. If it should not be in
the repository: delete `snapshot/` and `server/utils/snapshot.ts`, and the few lines that mention `usesSnapshot` in
`server/api/content.get.ts`, `server/api/media/[...slug].ts`, `server/utils/children.ts`, `human-vote.ts` and
`photo-wall.ts`.
