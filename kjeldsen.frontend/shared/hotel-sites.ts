/**
 * How the static hotels under `/hotel-sites/` are kept away from the site that serves them.
 *
 * They are HTML, CSS and JavaScript written by AI models, and they come from this very origin. The sandbox takes
 * that origin away from them: no cookies, no storage, no reading of any page or answer of kjeldsen.dev. The frame
 * on /hotels has it as an attribute and every response carries it as a header, so a hotel opened in a tab of its
 * own is as harmless as one in the frame. Adding `allow-same-origin` would undo all of it.
 *
 * Read by nuxt.config.ts (routeRules) and by the frame itself, so the two cannot drift. See knowledge/hotel-tour.md.
 */
export const HOTEL_SITES = '/hotel-sites'

export const HOTEL_SANDBOX = 'allow-scripts allow-popups allow-popups-to-escape-sandbox'

// Named, not 'self': that way they can be held to a path, and nothing rests on what 'self' means to a browser once
// the document's own origin is gone. localhost is for a local run; in production it reaches nothing.
const ORIGINS = ['https://kjeldsen.dev', 'https://www.kjeldsen.dev', 'http://localhost:*']

const sites = ORIGINS.map((origin) => `${origin}${HOTEL_SITES}/`).join(' ')
// Their pictures are served by the CMS, through this app's media route.
const media = ORIGINS.map((origin) => `${origin}/api/media/`).join(' ')

const POLICY = [
  `sandbox ${HOTEL_SANDBOX}`,
  `default-src ${sites} data: blob: 'unsafe-inline' 'unsafe-eval'`,
  `img-src ${sites} ${media} data: blob:`,
  `media-src ${sites} ${media} data: blob:`,
  "object-src 'none'",
  "form-action 'none'",
]

export const HOTEL_SITE_HEADERS: Record<string, string> = {
  'Content-Security-Policy': POLICY.join('; '),
  'X-Robots-Tag': 'noindex',
  'Referrer-Policy': 'no-referrer',
  // Fonts, module scripts and fetches come from a document without an origin, so they are cross-origin even here.
  'Access-Control-Allow-Origin': '*',
  // no-transform keeps Cloudflare from rewriting the e-mail addresses in the pages: the script that puts them
  // back is not one the policy lets in.
  'Cache-Control': 'public, max-age=3600, no-transform',
}
