import { HOTEL_SITES } from '~~/shared/hotel-sites'

/**
 * Nothing under `/hotel-sites/` but the files themselves.
 *
 * Nitro serves files before it runs any middleware, so a request that gets here asked for one that does not exist.
 * It is answered here: the output cache, the page renderer and the CMS behind it never hear of it.
 *
 * Middleware runs in the order of the file names, and this one has to stay ahead of output-cache.ts.
 */
export default defineEventHandler((event) => {
  const path = event.path.split('?')[0]!
  if (path === HOTEL_SITES || path.startsWith(`${HOTEL_SITES}/`)) return noSuchHotelPage(event)
})
