# The ten umbracommandments

How the owner builds Umbraco sites, from their talk at the Umbraco DK Festival 2026
([slides and notes](https://github.com/kasparboelkjeldsen/umbdkfestival-2026-talk)). They hold for this
site: read them before changing a document type, a data type, the content tree or `Program.cs`.
Strong opinions, held loosely. The talk ends on doing what is right for the project, so a
departure is fine when there is a reason, and the reason is written below.

The talk's own package (`Umbraco.Community.Sinners`, the Penance Board) is **not** to be installed here.

| | The rule | What it means here |
|---|---|---|
| I | **Content is not composable** | Taking a composition off a type deletes what editors wrote in it, and no old version brings it back. So a composition never holds content: share the *data type* and give each page type a property of its own. Compose what the page survives without: settings, SEO, references. The test: is there still a page worth visiting without it? |
| II | **Four kinds of document type** | `pages`, `blocks`, `data` (never shown by itself) and `compositions` (only ever composed). One folder each and nothing else at the root. Content that several pages share is an element in the Library, not a "repository" in the tree. |
| III | **The root is bare, and a folder is only a folder** | Data types: Umbraco's own in `umbraco`, ours in `custom/<editor alias>`, such as `custom/Umbraco.BlockList`. Named for where they are used (`Header Block - Level`). Look for one to reuse before making one. Nothing loose at the root of Media. A dictionary parent has no text. |
| IV | **Compose in a composer** | `Program.cs` stays as Umbraco ships it. A feature registers itself in an `IComposer` beside its code, its middleware in an `UmbracoPipelineFilter`. What is not Umbraco's (Key Vault, Application Insights, CORS) is an extension method on the builder. |
| V | **Production runs in production mode** | `Runtime:Mode` is `Production` in `appsettings.json` and `BackofficeDevelopment` in the Development file. It also wants HTTPS, an application URL, a Release build and `ModelsMode: Nothing`, and Umbraco will not start without them. |
| VI | **Names** | Aliases in English camelCase, dictionary keys in dotted PascalCase. Danish belongs in labels. |
| VII | **Views render, they do not search** | There are no views here, but the same goes for the frontend's components and the Delivery API: no walking the tree to draw a page. A route on the server fetches, once, and caches. |
| VIII | **Umbraco is not your database** | Votes, notes, visits and other things that grow go in a table of their own ([human-vote.md](human-vote.md)). A warning sign is over 500 children of one type or over 100 versions of a page. |
| IX | **The root is not a page** | The root document is the site: what is around every page, and nothing to look at. The front page is below it. |
| X | **uSync, when not on Umbraco Cloud** | Everything the solution needs is in the repository. A change made in the live backoffice or through the API is not finished until its files are in `uSync/v19`. |

## How each looks on this site

**I.** *Hero* is a property on each of the five page types, all on the data type *Hero*. It was a
composition for a few hours on 2026-12-26. The three compositions left hold settings, SEO and the
navigation links.

To move a property out of a composition and keep what is in it: give each type a property with a
temporary alias, the same data type and a tab of the same name; copy the values, save and publish;
take the composition off; give the property its real alias. The values follow the property, not the
alias. Never take the composition off first.

**II.** `Writer` is a page: it has an address. `data/content/WriterElement` is its likeness for the
Library, and that is what a post picks as its writer. Editing it there drops the posts from the
frontend's cache: the Delivery API gives them no cache key for a Library element, so
`ElementPublishedCacheKeyHandler` finds them through Umbraco's own references.
Project Game is in `data/the project game`: temporary, and its own code reads it.

**IV.** `PipelineComposer`, `McpComposer`, `EngageComposer`, `Services` and the ones beside each feature.
`DevelopmentAiKeyComposer` has to run after Umbraco.AI's own, and says so. The Engage patch is not in a
composer: it must run before anything Umbraco does, and after Key Vault.

**V.** Document types can still be changed in the live backoffice. That is on purpose: it is where the
owner works. Production mode closes templates, models and debug mode, not types.

**IX.** *kjeldsen.dev* (`siteRoot`, no template) holds the navigation, *Footer links* and *Footer text*.
*Home* is below it and carries the hostnames, one of them the plain `/`. Leave that one: the frontend
asks on the CMS's own hostname, and a page that is not a root only answers on hostnames it has. Without
it every page is a 404. The frontend reads the root through `/api/site`, and finds it by asking the
front page what it is under. Code that looks pages up by address starts from the hostnames, not from
the roots (`HeadlessContentFinder`).

**X.** uSync exports by itself only on a local run. After a change on the live CMS, write the files by
hand or export from a local copy. To check that they are true, start an empty LocalDB copy from them
([local-development.md](local-development.md)) and compare its types with live. The first time that was
done it found four dropdowns that had one editor in the repository and another in production: every page
with a heading failed on a fresh copy.
