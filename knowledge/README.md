# knowledge

Working notes for kjeldsen.dev — the things that are not obvious from the code, and the reasons
behind decisions that look strange without context.

| Note | What it covers |
|---|---|
| [local-development.md](local-development.md) | Running the backend locally: the shared production database, what that implies, and the LocalDB profile for a throwaway copy |
| [umbraco-18-upgrade.md](umbraco-18-upgrade.md) | The 17 → 18 upgrade: package matrix, code changes, and the traps that cost real time |
| [umbraco-19-upgrade.md](umbraco-19-upgrade.md) | The 18 → 19 upgrade: .NET 11, package matrix, the search index that dropped the site, rehearsing on a copy of production, what was archived |
| [application-insights-3.md](application-insights-3.md) | The 2.x → 3.x move onto OpenTelemetry: the span-processor 404 filter, the Serilog sink's own configuration, and why the 404 warnings vanished |
| [upstream-findings.md](upstream-findings.md) | Portability and correctness findings worth reporting upstream |
| [frontend-v2.md](frontend-v2.md) | Rebuilding the frontend: where OpenAPI moved in 18, what to keep from V1, and what the personalization round trips cost |
| [caching-and-personalization.md](caching-and-personalization.md) | Segment-aware caching without a re-rendering frontend: what Front Door can't do, what Engage already exposes, and the resulting design |
| [umbraco-mcp.md](umbraco-mcp.md) | Running the Umbraco MCP server locally: where the secret lives, the HTTPS/dev-cert traps, and tool-count cost |
| [production-deploy.md](production-deploy.md) | The 2026-09-03 production deploy: fresh database, unattended install, the traps (stale assemblies, one-shot uSync import, startup probe, forwarded ports) and where the backup is |
| [engage-headless-v2.md](engage-headless-v2.md) | How the V2 frontend is wired to Engage: one pageview per navigation, segments resolved by Engage, what to verify |
| [generated-graphics.md](generated-graphics.md) | Illustrations drawn by the model: the Generated Graphics media type, the save-time generation through Umbraco.AI, the SVG/GSAP contract and how the frontend plays it |
| [data-visio.md](data-visio.md) | Charts drawn by the model from a pasted dataset: the Data Visio block, the ECharts contract, server-rendered stills, sizing by grid span |
| [preview.md](preview.md) | The backoffice Preview button through the V2 frontend: the package's handshake, the preview pass, why drafts are fetched by id and never cached |
| [umbracommandments.md](umbracommandments.md) | **The ten rules for building Umbraco sites**, what each means here, and how to get a property out of a composition without losing what is in it |
| [blocks.md](blocks.md) | Every block in the grid: properties, what the frontend does with each, the Table block's JSON format, and how to write blocks through the API |
| [theatre.md](theatre.md) | The paper theatre: where the design lives, and how older pages are shown in its blocks without touching their content |
| [theatre-go-live.md](theatre-go-live.md) | Putting the paper theatre live: three releases, what to check after each, the way back, and what has not been tried |
| [blog-guide.md](blog-guide.md) | Self-contained brief for drafting a post: the block notation, what each block takes, how to choose tables versus charts, an example draft. Hand it to any model with the notes |
| [slowpoke-space.md](slowpoke-space.md) | The SlowPoke team space API: one table of edits the server cannot read, tokens as hashes in a setting, the three endpoints |
| [human-vote.md](human-vote.md) | The blind reader vote and its live table: what is stored, how votes are counted, how it stays blind, adding a poll |
| [hotel-tour.md](hotel-tour.md) | `/hotels`, the models' websites in a frame: where the parts are, and how code written by models is kept from running as kjeldsen.dev |

## A note on sources

Everything here is derived from behaviour that is observable from the shipped NuGet packages —
error messages, embedded SQL resources, public types and their signatures. This repository is
public, so nothing here comes from any non-public source, and no credentials appear in these notes.
Local admin passwords live in .NET user secrets, never in the repository.
