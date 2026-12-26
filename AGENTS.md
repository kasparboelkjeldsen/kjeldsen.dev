# Notes for agents working on kjeldsen.dev

A headless Umbraco 19 backend (`kjeldsen.backend/`), a Nuxt 4 frontend (`kjeldsen.frontend/`) and
Pulumi infrastructure (`kjeldsen.infra/`). The repository is public: never commit a secret.
`kjeldsen.benchmark/` is a standalone model benchmark with its own README and its own Umbraco
scaffold; it is not part of the site and nothing in the site builds or deploys it.
Local runs share the production database (see `knowledge/local-development.md`).

The `knowledge/` folder holds the notes that are not obvious from the code; its README is the
index. Read the note for the area before changing it.

## Changing Umbraco itself

The owner has ten rules for how an Umbraco site is built, and this one keeps them:
[knowledge/umbracommandments.md](knowledge/umbracommandments.md). Read it before touching a document
type, a data type, the content tree or `Program.cs`. The ones that are easiest to break:

- **Never put content in a composition.** Taking it off a type deletes what is in it, for good. Share the data type.
- Document types live in `pages`, `blocks`, `data` or `compositions`. Data types live in `custom/<editor alias>`. Nothing at the root.
- `Program.cs` stays as Umbraco ships it. Register things in an `IComposer` beside the feature.
- The root document is the site, not a page. The front page is below it.
- A change made on the live CMS is finished when its files are in `kjeldsen.backend/uSync/v19`.

## Writing content through the API or the Umbraco MCP

Pages are block grids. [knowledge/blocks.md](knowledge/blocks.md) is the catalogue: every
block's alias, key, column spans and properties, the grid JSON a page is written as, the Table
block's JSON format and the Data Visio block's brief. Read it before writing content.

To draft a post from notes and data, use [knowledge/blog-guide.md](knowledge/blog-guide.md): it
defines the `[HEADER]` / `[RTE]` / `[TABLE]` / `[CHART]` draft notation that the placer then maps
onto the blocks above.

Text fields across the site accept `**bold**` and `--italic--` as emphasis markers; nothing else
in a text field becomes markup.

**Never publish a post to look at it.** kjeldsen.dev is on Umbraco's community blog list, so the
first publish of a post is announced on Umbraco's Discord and other community channels; there is
no publishing, inspecting and fixing before anyone notices. Agents save drafts only, the
backoffice's Preview button shows a saved draft through the real frontend
([knowledge/preview.md](knowledge/preview.md)), and the owner publishes.

A page created through the API from a local run needs a re-save and publish before production
routes it (`knowledge/local-development.md`); that is the owner's final publish, not a check. Saves that trigger generation (graphics, charts)
wait for the model; do one at a time.
