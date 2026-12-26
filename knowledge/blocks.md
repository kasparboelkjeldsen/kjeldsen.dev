# Blocks

Every page body is a **block grid** (`defaultGrid` data type, twelve columns). This note is the
catalogue: what each block takes, what the frontend does with it, and how to write one through the
Management API or the Umbraco MCP. The frontend maps aliases to components in
`kjeldsen.frontend/app/components/content/BlockResolver.vue`; a block without a component renders
a labelled placeholder rather than nothing.

## Writing blocks through the API

The grid property's value is Umbraco's block grid JSON:

```json
{
  "layout": { "Umbraco.BlockGrid": [
    { "$type": "BlockGridLayoutItem", "columnSpan": 12, "rowSpan": 1, "areas": [], "contentKey": "<guid>", "settingsKey": null }
  ] },
  "contentData": [
    { "contentTypeKey": "<element type key>", "key": "<guid>", "values": [
      { "editorAlias": "Umbraco.TextBox", "culture": null, "segment": null, "alias": "headerTitle", "value": "..." }
    ] }
  ],
  "settingsData": [],
  "expose": [ { "contentKey": "<guid>", "culture": null, "segment": null } ]
}
```

One layout item, one contentData item and one expose entry per block, all on the same key.
Dropdown values are arrays (`["H2"]`), also for the dropdowns that hold one value; media pickers are arrays of
`{ "key": <guid>, "mediaKey": <media guid>, "mediaTypeAlias": "Image", "crops": [], "focalPoint": null }`;
rich text is `{ "markup": "<p>...</p>", "blocks": null }`. The archive on the owner's machine (`C:\code\kjeldsen.dev-archive\kjeldsen.experiment\visio`) keeps
scripts that write whole pages this way. Pages vary by culture (`en-US`) even though properties do
not. A page created from a local run needs a re-save and publish before production routes it.
Publishing announces the post to the Umbraco community (see `AGENTS.md`): save drafts, inspect
them with Preview, and leave the publish to the owner.

**Column spans.** A block spanning 12 owns the row and may break out of the text column (images,
code, charts, tables do); 6 sits beside a neighbour on a wide screen and stacks on a phone.
Everything is allowed at root and in areas.

**Emphasis markers.** Plain-text fields across the site accept `**bold**` and `--italic--`; the
frontend escapes the text and turns only those into styled spans (`app/utils/marks.ts`). Nothing
else in a text field becomes markup.

## The blocks in use

### Header Block - `headerBlock` (`9ede4277-930d-4106-b18c-b3380269d981`), 12 only

| Property | Editor | Notes |
|---|---|---|
| `headerTitle` | Textstring | The heading, with emphasis markers. |
| `headerLevel` | Dropdown | `H1` to `H5`. Level 2 headings get an id and feed the post outline. |

### RTE Block - `rteBlock` (`387fbbea-8c41-4019-ac76-c3e6e590f6e1`), 6 or 12

| Property | Editor | Notes |
|---|---|---|
| `richText` | Rich text | Rendered as the article's prose. Emphasis markers work inside the markup too; real `<strong>`/`<em>` are styled to match. |

### Code Block - `codeBlock` (`f618abe7-aaac-4ad7-927c-4d39b15c975d`), 6 or 12

| Property | Editor | Notes |
|---|---|---|
| `code` | Markdown editor | A fenced block: ```` ```csharp ... ``` ````. The language on the fence picks the grammar; the fences are dropped. Highlighted on the server (`server/utils/highlight.ts`) with grammars for csharp, json, html, typescript, javascript, bash, yaml, xml, css, vue, powershell, razor and markdown; anything else renders plain. A copy button comes with it. |

### Image Block - `imageBlock` (`1495d116-fbc6-4c94-905d-65c841fe85d0`), 6 or 12

| Property | Editor | Notes |
|---|---|---|
| `image` | Media picker (Image or Generated Graphics) | A photo is served through `/api/media` with a srcset per shape; a Generated Graphics item is inlined as SVG with its GSAP timeline ([generated-graphics.md](generated-graphics.md)). |
| `altText` | Textstring | |
| `bottomText` | Textstring | Caption under the picture. |
| `cropPreference` | Dropdown | `Ratio` (16:9, default), `Square`, `Slim` (4:1), `None`. Picks the crop ladder, not an alias. |

### Open Image Block - `openImageBlock` (`0da33810-d90d-451c-beb8-858ebe1a487b`), 6 or 12

An Image Block that opens. In the page it is the same picture, crop ladder, frame and caption
(`OpenImageBlock.vue` renders `ImageBlock.vue` with `zoom`), plus a corner badge and a zoom-in
cursor. Clicked, it opens `ImageLightbox.vue`: a native modal `<dialog>` with the **whole,
uncropped** image, as large as the screen allows and never upscaled past the original. The
opened image is still resized through `/api/media` (a WebP srcset from 480 to 2000 px wide,
capped at the original's width); zooming in switches the `sizes` hint so the browser fetches the
largest. Wheel, pinch, double click or double tap zoom (up to 4x) about the cursor or fingers;
a zoomed picture pans with a drag, and an unzoomed one is dismissed by dragging it up or down.
Escape, the close button or a tap beside the picture closes it; `+`, `-`, `0` and the arrows work
from the keyboard. Focus returns to the picture.

| Property | Editor | Notes |
|---|---|---|
| `image` | Image Media Picker (images only), mandatory | Same media JSON as `imageBlock.image`. Generated Graphics are not offered here. |
| `altText` | Textstring | Also the dialog's accessible name. |
| `bottomText` | Textstring | Caption under the picture and at the foot of the opened view. |
| `cropPreference` | Dropdown | As on the Image Block; only the in-page picture is cropped. |

### Read More Block - `readMoreBlock` (`5eaba068-1493-4873-81ea-a893365c1d97`), 6 or 12

Text that starts folded: about four lines show, fading out, above a pill button carrying the
label. Opening animates the height to the full text, melts the fade and draws a sky-to-ember rule
down the left edge; the button becomes the close label and the chevron turns. Closing a long text
from below scrolls the block back into view. Text that fits inside the fold shows whole with no
button. The whole text is in the server-rendered markup (`ReadMoreBlock.vue`).

| Property | Editor | Notes |
|---|---|---|
| `label` | Textstring | The button. Empty means "Read more". Emphasis markers work: `How the --segment-aware-- cache works`. |
| `text` | Rich text (`Read More Rich Text`, `52308e7d-8261-4ce2-9214-476a0277ca36`), mandatory | Text only: paragraphs, bold, italic, underline, strike, sub/superscript, links, lists, quotes, rules. No images, media, embeds, tables, code blocks, headings or source editing. Written as `{ "markup": "<p>...</p>", "blocks": null }`; emphasis markers work. |
| `closeLabel` | Textstring | Optional; the button once open. Empty means "Show less". |

### Table Block - `tableBlock` (`c8d9e0f1-2a3b-4c5d-8e6f-7a8b9c0d1e2f`), 6 or 12

| Property | Editor | Notes |
|---|---|---|
| `table` | Textarea | JSON, format below. |
| `caption` | Textstring | Under the table, and the table's accessible name. |

Rendered by `TableBlock.vue` through the parser in `shared/table.ts`. A table wider than its cell
scrolls sideways inside its frame.

```json
{
  "columns": [
    "Package",
    { "key": "version", "label": "Version", "mono": true, "nowrap": true },
    { "key": "size", "label": "Size (MB)", "align": "right" }
  ],
  "rows": [
    ["Umbraco.Cms", "18.2.0", 42.1],
    { "Package": "Umbraco.AI", "version": "18.4.0", "size": 7.3 },
    [{ "text": "Umbraco.Engage", "href": "https://umbraco.com/products/umbraco-engage/" }, "18.2.1", { "text": "11.0", "muted": true }]
  ],
  "footer": ["Total", "", 60.4],
  "note": "Package sizes as unpacked, October 2026.",
  "mobile": {
    "columns": ["Package", { "key": "size", "label": "MB", "align": "right" }]
  }
}
```

- **Columns**: a label, or `{ key, label, align (left|center|right), mono, nowrap, width }`.
  `key` defaults to `label`; `width` is a CSS width.
- **Rows**: an array of cells in column order, or an object keyed by column `key` (or label).
  Missing cells are empty.
- **Cells**: a string, number, boolean or null, or `{ text, strong, muted, mono, href, align }`.
  `href` takes `https://`, `/`, `#` and `mailto:` only. Numbers are formatted with thousands
  separators (up to three decimals); a column whose body is all numbers right-aligns and goes
  monospace by itself.
- **`footer`**: one row rendered as totals. **`note`**: a footnote after the caption.
- **`mobile`**: the table below 48 rem. Same shape; whatever it leaves out comes from the desktop
  table. `columns` alone re-projects the desktop rows onto those columns by key (a subset or a
  reorder needs no rows of its own); `rows` alone keeps the columns and swaps the rows. Both
  variants are in the server-rendered markup and CSS picks one by width.

Invalid JSON renders a small "Table JSON missing or invalid" panel.

### Data Visio Block - `dataVisioBlock` (`b7e4c2a1-6d3f-4e8b-9a5c-1f2d3e4a5b6c`), 6 or 12

A chart the model writes from a dataset on save. The whole story is in
[data-visio.md](data-visio.md); the editor's side:

| Property | Editor | Notes |
|---|---|---|
| `dataset` | Textarea | JSON object or array. Handed to the chart as-is; the model computes from it. |
| `prompt` | Textarea | What the chart should say: what to highlight, units, period, comparison. |
| `chartType` | Dropdown | `Auto` or one of Bar, Horizontal bar, Stacked bar, Line, Area, Scatter, Bubble, Pie, Donut, Radar, Heatmap, Treemap, Sunburst, Sankey, Funnel, Gauge, Boxplot, Candlestick, Graph. |
| `model` | Dropdown | `Sonnet 5.5 (fast)` or `Opus 5.5 (best)`; empty means Sonnet. |
| `caption` | Textstring | Under the chart. |
| `regenerate` | Toggle | One-shot: redraw on the next save; clears itself. |

`summary`, `spec`, `meta`, `generationStatus` and `generationHash` on the *Generated* tab are
written by the model; do not set them when creating a block. The save waits for the model, 20-60
seconds a chart, so write charts one or two at a time. Generation needs an Anthropic key that
decrypts on the saving server: production has one, a local run needs the development key from
user secrets ([local-development.md](local-development.md)).

### Spotlight Block - `spotlightBlock` (`a34c3bf8-3b46-4f88-9bb0-09b0ed11c963`), 6 or 12

A highlighted panel with an icon.

| Property | Editor | Notes |
|---|---|---|
| `header` | Textstring | Emphasis markers work. |
| `text` | Rich text | |
| `iconImage` | Media picker | Shown at 96 px. |

### Vimeo Block - `vimeoBlock` (`37af3f54-4f3f-47ea-858e-9556f6e7c9cf`), 12 only

| Property | Editor | Notes |
|---|---|---|
| `url` | Textstring | A vimeo.com page URL; the numeric id is embedded. Anything else renders nothing. |

### Video Block - `videoBlock` (`91bf5b6e-3566-5c65-8b33-3b44cadb60f5`), 12 only

| Property | Editor | Notes |
|---|---|---|
| `video` | Media picker (Video) | An MP4: H.264, the index at the front of the file so it can start before it is all there. |
| `poster` | Image Media Picker | A frame of the video. Shown until somebody presses play, and its shape is the video's. |
| `title` | Textstring | Optional. Under the video, and its name for a screen reader. |
| `text` | Textarea | Optional. What the video shows, for those who cannot watch it. |

For a video of our own, from the media library; `vimeoBlock` is for one on Vimeo. Nothing is fetched but the
poster until play is pressed. The file is in blob storage like all media and goes out through `/api/media`, where
Cloudflare keeps an `.mp4` for a month (`server/api/media/[...slug].ts`) and answers the byte ranges a player asks
for. Cloudflare's free plan caches files up to 512 MB; keep a video to a few MB anyway. No sound of its own accord:
the block never plays by itself.

### Cache Key Example Block - `cacheKeyExampleBlock` (`2fbb5f26-eb3b-443e-80ac-5699dcbab4ea`), 6, 9 or 12

No properties. Prints the cache keys of the page it sits on, for the caching posts. The block
catalogue filter (`code/blockfilter/`) only offers it on the *umbraco packages* page and pages
whose name contains "Caching". The filter only trims what the backoffice offers; a block written
through the API lands wherever it is put.

### Api User Test - `apiUserTest` (`569c6ba9-0dd0-4974-8e82-b2103a5b0aed`), 6 or 12

No properties. Two buttons that call the Delivery API from the browser, anonymously and as a
deliberately published, read-one-node API user, for the post about API users.

### Dangerously Inline Script - `dangerouslyInlineScriptBlock` (`e453a100-f9f0-4178-9b68-c5d9ced53aa2`), 6 or 12

Raw HTML, written out verbatim with no sanitising and no wrapper element: markup, `<style>` and
`<script>` land straight in the grid cell. Safe only because the site has one editor. HTML that
starts with a comment trips Vue's hydration, which then re-renders it on the client; start with
an element or text. Scripts run on a server-rendered load and
again after a client-side navigation (`DangerouslyInlineScriptBlock.vue` re-creates them then,
since innerHTML never runs a script), so a script that registers global listeners should guard
against a second run. `document.write` only works on the server-rendered load.

| Property | Editor | Notes |
|---|---|---|
| `html` | Code editor (`HTML Code Editor`, `6a78e1c4-549e-4b8f-8415-41497cf8fec1`) | Rendered exactly as written. |

### can-present Deck - `canPresentBlock` (`90a96c88-caa5-4e8a-b634-ce4ec3e5ae48`), 12 only

A [can-present](https://github.com/kasparboelkjeldsen/can-present) deck (an infinite-canvas talk)
played in the page by the `can-present` npm package's `<CanPresentPlayer>`. The reader clicks into
it and steps through with the arrow keys, O for the overview, or takes it full screen; keys only
move it while it has focus, and it never touches the page's URL. Offered on Blog Post Pages only
(`code/blockfilter/`).

**Making a deck file.** In the can-present repo, `npm run pack-deck -- <deck> --out <name>.json`
packs a deck without the engine (tens of kB). Upload that as a File. **Name it `.json`**, not the
packer's default `.canpresent`: the Azure Blob media handler only serves extensions it knows and
answers 404 to the rest, and the player does not care about the name. `examplecanpresent.json` in
the media library's `decks` folder is the packed example deck.

**How it renders.** The server writes the empty 16:9 stage (`CanPresentStage.vue`, also the
loading and error state); `CanPresentDeck.vue` loads the player in the browser only, as its own
chunk, so pages without a deck never fetch the engine. A deck file is code, run in the page with
`new Function`: only upload your own. The backoffice block preview runs no scripts and shows the
stage. `shared/can-present.d.ts` types the package until it ships its own.

| Property | Editor | Notes |
|---|---|---|
| `deck` | Media picker (`Deck File Picker`, `bfa3207c-e4e0-4a61-b0d0-a94ffb5cf64a`: Files only, one), mandatory | The packed deck, uploaded as a File (see above). Same media JSON as the other pickers, with `"mediaTypeAlias": "File"`. |
| `startScene` | Textstring | Optional scene id to open on (the part after `#` in a deck's URL). Empty starts at the first scene. |
| `caption` | Textstring | Under the deck. Emphasis markers work. |

### Photo Wall Block - `photoWallBlock` (`a07c4f3e-91d6-4b58-8e2a-5f3d7c6b1e04`), 6 or 12

A media folder as a wall of white-framed prints, hung a little crooked, with a note under each.
Clicked, one fills the screen in the same lightbox as the Open Image Block, with buttons, arrow keys
and a sideways swipe to the ones beside it.

| Property | Editor | Notes |
|---|---|---|
| `folder` | Media picker (`Media Folder Picker`, `3b9e6a70-8d15-4c2e-a4f7-6e1c0d5b8a92`: one Folder), mandatory | Tick the card's corner to pick a folder; clicking its middle opens it. Same media JSON as the other pickers, with `"mediaTypeAlias": "Folder"`. |
| `note` | Textstring | Under every picture. Empty: the name of the subfolder the picture is in, or the picture's own name when it lies directly in the folder. Emphasis markers work. |
| `caption` | Textstring | Under the whole wall. Emphasis markers work. |

So either a folder of one model's screenshots with the note `neon`, or one folder with a folder per
model in it and no note. One level of subfolders is read, images only, 120 pictures at most, in the
media library's own order.

The block holds only the folder. `server/utils/photo-wall.ts` reads it through the media Delivery
API (`DeliveryApi:Media`, with the API key only) when the page's payload is made, so a picture added
to the folder shows within an hour, or when the page is published. A print is a square cut around the
focal point; a picture much taller than wide and without one is cut from the top, which is where a
screenshot of a page has something to show.

### Human Vote Block - `humanVoteBlock` (`6f1d2c58-3b7a-4e0f-9c46-8a5e7b1d9f20`), 12 only

A blind vote between two pictures at a time. The whole story is in [human-vote.md](human-vote.md).

| Property | Editor | Notes |
|---|---|---|
| `poll` | Textstring | Which vote. Empty means `hotels`. |
| `header` | Textstring | Empty means "Before you read: which hotel is better?" Emphasis markers work. |
| `text` | Textarea | What the reader is asked. Has a default. Emphasis markers work. |
| `rounds` | Numeric | Pairs before the names are offered, 1 to 20. Empty means 6. |

### Human Vote Table Block - `humanVoteTableBlock` (`d92b7e14-50c3-4f6a-b8e1-2c7f4a9d6e31`), 12 only

The ranking of a Human Vote, AI judges and readers together, updated every eight seconds while it is
on screen and at once when the reader votes in the block above.

| Property | Editor | Notes |
|---|---|---|
| `poll` | Textstring | As on the Human Vote Block. |
| `caption` | Textstring | Under the table, before the count of votes. Emphasis markers work. |

### The theatre blocks

Eleven blocks made by the *Theatre* migration plan (`code/theatre/TheatreBlocksMigration.cs`), for the
design described in [theatre.md](theatre.md). One of each is on the frontend's demo page `/prop-room/`
when it runs on the snapshot. Emphasis markers work in all of their text except the figures' names.

**Figures.** `figure`, `leftFigure` and `rightFigure` take a name from the *Paper Figure* data type
(`bb07bbdd-9107-46bf-bfa7-a9a69b533ded`): `cat`, `robot`, `bell`, `hotel`, `cactus`, `cloud`, `mannequin`, `guest`, `mask`, `cutout`, `door`, `bargain`, `theatre`, `tower`, `chest`, `rabbit`, `kindness`, `scissors`, `room`, `street`, `night`, `hotelcat`. They are drawn in `app/theatre/figures.ts`; a new one goes there and in the data
type's list. `room`, `street`, `night` and `hotelcat` are small scenes rather than figures and suit an act
better than a cut-out. A name that is not there shows nothing.

#### Act Block - `actBlock` (`250ac705-e160-4c52-baca-316ad2bcd763`), 12 only

Opens a section of a post: a heading, numbered by itself, with a figure on a strip of stage.

| Property | Editor | Notes |
|---|---|---|
| `title` | Textstring, mandatory | The heading. It is numbered by the page (Act 1, Act 2) and is in the outline. |
| `text` | Textarea | Optional. A line or two under the heading. |
| `figure` | Dropdown |  |

#### Line Block - `lineBlock` (`240f3451-2383-4992-ae66-b4458cd7e202`), 6 or 12

One line that stands alone: an epigraph, something somebody said, or a letter.

| Property | Editor | Notes |
|---|---|---|
| `text` | Rich text, mandatory | The line. |
| `who` | Textstring | Who said it, or signed the letter. |
| `look` | Dropdown | epigraph (when empty): centred between two rules. spoken: a speech bubble from the figure. letter: a sheet of paper, for something quoted at length. |
| `figure` | Dropdown | Who is speaking, for the spoken look. |

#### Dictionary Entry Block - `entryBlock` (`899b9de0-2ed4-443b-974a-e27bd5f90e36`), 12 only

A word and what it means, as in a dictionary.

| Property | Editor | Notes |
|---|---|---|
| `word` | Textstring, mandatory |  |
| `sound` | Textstring | Optional. How it is said, without the brackets. |
| `kind` | Textstring | Optional. noun, verb and so on. |
| `text` | Rich text, mandatory | What it means. |

#### Programme Block - `programmeBlock` (`88b46d3c-3248-4d06-bed9-90ea6a4a967b`), 6 or 12

The short version, on the gold insert of a programme.

| Property | Editor | Notes |
|---|---|---|
| `title` | Textstring | Empty means "The short version". |
| `text` | Rich text, mandatory |  |

#### Cast Block - `castBlock` (`a2f0c04b-0e89-49be-9cdb-b1aa973892c7`), 6 or 12

Who plays whom: names and roles with dots between them.

| Property | Editor | Notes |
|---|---|---|
| `title` | Textstring | Empty means "The cast". |
| `rows` | Textarea, mandatory | One to a line: Name \| role. |
| `note` | Textstring | Optional. Under the list. |

#### Numbers Block - `figuresBlock` (`f2a69c64-dcf7-4c83-84ea-b1e777d3ed2c`), 12 only

Two to four numbers, large, with a word or two under each.

| Property | Editor | Notes |
|---|---|---|
| `rows` | Textarea, mandatory | One to a line: 93 \| runs. |
| `note` | Textstring | Optional. Under the numbers. |

#### Cut-out Block - `cutOutBlock` (`7ad0d59a-ab9f-475c-a3a9-5e155de50ca1`), 4, 6 or 12

A few words on coloured paper with a dashed line to cut along, and a figure on top.

| Property | Editor | Notes |
|---|---|---|
| `title` | Textstring, mandatory |  |
| `text` | Rich text |  |
| `figure` | Dropdown |  |
| `paper` | Dropdown | The colour of the paper. Empty means sky. |

#### Aside Block - `asideBlock` (`8d20d492-e980-43d6-8bc7-e0cb661b5640`), 6 or 12

Something said beside the story: a note, a stage direction or a warning.

| Property | Editor | Notes |
|---|---|---|
| `title` | Textstring | Optional. |
| `text` | Rich text, mandatory |  |
| `tone` | Dropdown | note (when empty), direction (in brackets and italics) or warning (mind the trapdoor). |

#### Ticket Block - `ticketBlock` (`35f02251-27a3-43d7-a102-6eddf120c347`), 12 only

A ticket to another page: a stub with a picture, a few words and one link.

| Property | Editor | Notes |
|---|---|---|
| `title` | Textstring, mandatory |  |
| `text` | Rich text |  |
| `link` | Multi URL picker, mandatory | Where it goes. The first link is used. |
| `linkText` | Textstring | Empty means the link's own title. |
| `figure` | Dropdown | On the stub, when there is no image. |
| `image` | Media picker (one image) | On the stub. |
| `award` | Textstring | Optional. What it has won: under the title, with a rosette. |

#### Comparison Block - `comparisonBlock` (`8e24e91a-0321-413a-9f90-3096e64a4580`), 12 only

Two things face to face.

| Property | Editor | Notes |
|---|---|---|
| `leftTitle` | Textstring, mandatory |  |
| `leftText` | Rich text |  |
| `leftFigure` | Dropdown |  |
| `rightTitle` | Textstring, mandatory |  |
| `rightText` | Rich text |  |
| `rightFigure` | Dropdown |  |
| `note` | Textstring | Optional. The verdict, under the two. |

#### Portrait Block - `portraitBlock` (`13c2baa2-3d2b-4eed-8176-a4321f0ecfef`), 12 only

Somebody: a photo on a stick, a name, labels and a few words.

| Property | Editor | Notes |
|---|---|---|
| `image` | Media picker (one image), mandatory |  |
| `who` | Textstring, mandatory |  |
| `labels` | Textarea | One to a line. One that ends in `×2` (to `×9`) has been given out that often: a rosette, and as many sheets of paper. |
| `text` | Rich text |  |

#### Posts Block - `postsBlock` (`a93f8a20-4ca2-512e-a7f4-4bc3c2b3555f`), 12 only, not inside other blocks

The posts under a page, as playbills on the wall, newest first.

| Property | Editor | Notes |
|---|---|---|
| `title` | Textstring | Optional. Over the bills. |
| `from` | Content picker | The page whose posts to show, such as the blog. Empty means the page the block is on. |
| `count` | Numeric | Empty means all of them. |
| `featured` | True/false | The newest is larger, and on tonight. For the blog's own page. |
| `linkText` | Textstring | Optional. A link to that page, beside the title. |

## The hero blocks

The top of a page, in its *Hero* field: a block list (data type *Hero*, `37321d0f-aedf-56f6-916c-add7c4300719`) that
takes one block. Each page type has the property itself, and must: [umbracommandments.md](umbracommandments.md), I. They are not in the grid. [theatre.md](theatre.md) says what each page type shows when the
field is empty.

#### Stage Hero - `stageHeroBlock` (`11d07c68-bf2c-5b71-bb27-d2515466115f`)

The big stage with the paper cast. One page should have it: the front page.

| Property | Editor | Notes |
|---|---|---|
| `title` | Textstring, mandatory | Hangs over the cast. Emphasis markers work. |
| `lede` | Rich text | A sentence or two in front of the stage. |
| `links` | Multi URL picker | The first is the main one. |
| `show` | True/false | Puts the bell and the robot on the stage. Ringing it starts the play. |
| `note` | Rich text | Small, beside the buttons. A link to `#show` starts the play too. |
| `applause` | Textarea | Takes the place of the note once somebody has rung the bell. |

#### Wall Hero - `wallHeroBlock` (`9773e287-3e0b-5989-92b9-b367b5ea1f0e`)

The title under the valance, on the wall of the house. For most pages.

| Property | Editor | Notes |
|---|---|---|
| `title` | Textstring, mandatory | Emphasis markers work. |
| `lede` | Rich text | Optional. |
| `links` | Multi URL picker | Optional. The first is the main one. |

#### Picture Hero - `pictureHeroBlock` (`1df208f0-54ec-52e0-8d4e-2d992768463a`)

A small stage with a picture as its backdrop, and the title under it. A blog post gets one by itself; give it this block only to
say something else.

| Property | Editor | Notes |
|---|---|---|
| `title` | Textstring, mandatory | Emphasis markers work. |
| `lede` | Rich text | Optional. |
| `image` | Media picker (one image or Generated Graphics), mandatory |  |

**Links through the API.** In a multi URL picker, a link to a page is stored as a plain address when a link to another site
beside it has `null` for `published` or `trashed`, and a
picker with nothing but such links is saved and then refused at publishing. For a link to another site, send only `name`, `type`
(`external`), `url` and `target`. What the API answers with can be sent back as it is.

## Element types that are not grid blocks

| Alias | Key | What it is |
|---|---|---|
| `writerElement` | `e752af0d-e084-415f-9604-14d6313559c8` | `writerName`, `luckyNumber`; used by the blog post's writer picker, not the grid. |

The experiment blocks that had no frontend component (`imageBlockPersonalized`, `cardBlock` /
`card`, `funTimeWebEkg`, `funTimeWebMurderBlock`, `testBlock`) were deleted from the CMS in the
move to Umbraco 19, along with the `animal` and `zooHomepage` document types. Their uSync exports
are in the archive on the owner's machine (`C:\code\kjeldsen.dev-archive\content-model`).

## Adding a block

1. Create the element type (backoffice, MCP or Management API) and allow it in `defaultGrid` with
   its column spans; uSync exports both to `uSync/v19/` on save, and the shared database means
   production has it at once. Or let a migration plan do it, so it arrives with the code that needs
   it: derive a step from `AddBlocksMigration` (`code/blocks/`), as the Photo Wall does, and add the
   uSync files with the same keys.
2. `npm run gen` in the frontend (CMS running) regenerates the typed models.
3. A component in `app/components/blocks/` and a line in `BlockResolver.vue`. Server-side work per
   block (highlighting, chart stills) goes through `prepareBlock` in `server/utils/highlight.ts`.
4. Styles in `app/assets/css/` (`main.css` pulls in the rest), then `npm run build:cms-css` for `kjeldsen.backend/wwwroot/css/cms.css` so the
   backoffice preview matches.
5. An entry in `kjeldsen.backend/blockpreview/state.json`, or the editor shows a bar with the
   block's name instead of a preview.
6. A section here.

Two things Umbraco 19 is particular about in step 1: a property cannot be called `name` (the reserved
aliases fail with `InvalidPropertyTypeAlias`, and a migration plan stops there), and a dropdown for one
value is `Umbraco.DropDown.Single` with `Umb.PropertyEditorUi.Dropdown.Single`.
