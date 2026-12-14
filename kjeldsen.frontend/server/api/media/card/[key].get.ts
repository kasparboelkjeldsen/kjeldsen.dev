import { fetchGraphicCard } from '../../../utils/graphic-file'

/**
 * A Generated Graphics item as a social card: /api/media/card/<media key>.jpg
 *
 * Crawlers want `og:image` to point at an image they can show, and hardly any of them render an
 * SVG, so the CMS rasterises the drawing to a 1200x630 JPEG (GeneratedGraphicsFileController).
 * It sits beside the general media route rather than inside it because that route's job is
 * signing image-processing commands, and a card has none - the only query parameter here is `v`,
 * the drawing's revision, which makes a regenerated drawing a new URL for Front Door and browsers.
 */
export default defineEventHandler(async (event) => {
  const upstream = await fetchGraphicCard(event)

  setResponseHeaders(event, {
    'Content-Type': 'image/jpeg',
    'Cache-Control': 'public, max-age=31536000, immutable',
    'X-Content-Type-Options': 'nosniff',
  })
  return Buffer.from(await upstream.arrayBuffer())
})
