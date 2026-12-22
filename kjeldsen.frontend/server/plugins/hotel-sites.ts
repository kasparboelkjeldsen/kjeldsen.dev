import { HOTEL_SITES } from '~~/shared/hotel-sites'

/**
 * Two checks on a request for a hotel before Nitro looks for the file.
 *
 * 1. The sandbox header is set by a route rule, which goes by the path as it was asked for. The file handler reads
 *    more into a path than that: to it `//x/hotel-sites/...` is a host and a path, and it would hand out the file
 *    with no header on it - a hotel with all the rights of this site, one link away. Whatever names the folder
 *    without starting with it is refused.
 * 2. `/hotel-sites/<slug>/da` goes to `/hotel-sites/<slug>/da/`. The file handler answers both with the folder's
 *    index.html, and in the first every relative link and stylesheet of the page points one folder too high.
 *
 * The file handler comes before any middleware, so this is put in front of it, behind the route rules, which are
 * first of all.
 */
export default defineNitroPlugin((nitro) => {
  nitro.h3App.stack.splice(1, 0, {
    route: '/',
    handler: defineEventHandler((event) => {
      const [path = '', ...query] = event.path.split('?')
      if (!path.replace(/\\/g, '/').includes(`${HOTEL_SITES}/`)) return
      if (!path.startsWith(`${HOTEL_SITES}/`)) return noSuchHotelPage(event)

      // A file has an extension that starts with a letter; the 5 in `opus-5.5` is not one.
      if (path.endsWith('/') || /\.[a-z][a-z0-9]*$/i.test(path)) return
      return sendRedirect(event, `${encodeURI(path)}/${query.length ? `?${query.join('?')}` : ''}`, 302)
    }),
  })
})
