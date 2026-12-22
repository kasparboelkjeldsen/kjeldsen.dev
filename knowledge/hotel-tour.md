# The hotel tour

`/hotels`: the websites the models built for the benchmark post of December 2026, as static copies in a
browser-like frame, one at a time. A one-off, hardcoded in the frontend; the CMS knows nothing of it.

| What | Where |
|---|---|
| The page and the list | `kjeldsen.frontend/app/pages/hotels.vue` (the blog post's address is a constant in it) |
| The window with the frame | `app/components/site/HotelBrowser.vue` |
| Names, votes, costs, order | `shared/hotels.ts` |
| Which hotels have files, and their pages | `shared/hotel-manifest.json`, written by the exporter in umbraco.benchmark |
| The files | `public/hotel-sites/<slug>/` |
| The sandbox and the headers | `shared/hotel-sites.ts`, put on by `routeRules` in `nuxt.config.ts` |
| 404s, and paths that try to get around the headers | `server/middleware/hotel-sites.ts`, `server/plugins/hotel-sites.ts` |

A hotel that is not in the manifest is not offered. With an empty manifest the page says the hotels are closed.

## They must never run as kjeldsen.dev

The hotels are HTML and JavaScript written by AI models and served from the site's own origin. What keeps them
harmless is `Content-Security-Policy: sandbox` without `allow-same-origin`, on every response below `/hotel-sites/`:
the document has no origin, so no cookies, no storage and no reading of the site. The frame has the same sandbox as an
attribute. The rest of the policy lets them load from `/hotel-sites/` and pictures from `/api/media/`, and nothing else.

- **The policy names the site's origins** (`kjeldsen.dev`, `www`, `localhost`). On any other hostname, the App Service's
  own for one, the hotels load without styles, scripts or pictures. Add the hostname in `shared/hotel-sites.ts`.
- **Nitro's file handler and its route rules read a path differently.** `//x/hotel-sites/...` got the file and no header,
  which is a hotel with all the site's rights. The plugin refuses every path that names the folder without starting
  with it. After a Nitro upgrade, check that again with `curl --path-as-is`; the plugin also relies on the route rules
  being the first handler and the file handler the second.
- In `nuxi dev` files are served by another server, with the headers but without the plugin and the middleware.
- **The browser submits no forms**, and without `allow-forms` it does not even fire `submit` for a script to handle.
  Storage and cookies throw. The exporter puts a `_tour.js` first on every page that stands in for all three.
- `no-transform` in the Cache-Control is for Cloudflare, which otherwise replaces e-mail addresses in the HTML with a
  placeholder and a script of its own that the policy blocks.

## The address

A frame without an origin cannot be asked where it is. The bar shows the page last opened with the window's own buttons,
and "somewhere past" it once the frame has loaded something else.

The chosen hotel is in the address (`?hotel=<slug>`), and only the browser reads it. A render that had a query is kept
out of the output cache: Nuxt stores the address a page was rendered for in the page and trusts it over the address bar,
so a cached copy of somebody's link would open their hotel for everyone.
