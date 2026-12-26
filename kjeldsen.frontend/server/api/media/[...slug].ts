import { cmsBaseUrl } from '../../utils/delivery'
import { readMedia, usesSnapshot } from '../../utils/snapshot'
import { processingCommands, sign } from '../../utils/media'

/**
 * Streams CMS media through the frontend, signing image-processing commands on the way.
 *
 * Two things make this route load-bearing rather than a convenience:
 *
 * 1. The backend's `AbsolutePathApiUrlProvider` prefixes every delivery-API media URL with `/api`
 *    (kjeldsen.backend/code/delivery/Provider/AbsolutePathApiUrlProvider.cs), so images resolve
 *    against this origin. Without this route they hit the `/api` catch-all and 404.
 * 2. `Umbraco:CMS:Imaging:HMACSecretKey` is set, so ImageSharp answers 400 to any URL carrying
 *    processing commands without a valid `hmac`. Every crop the frontend asks for has to be signed.
 *
 * The signing rules live in server/utils/media.ts, because the block preview needs the same answer.
 */
export default defineEventHandler(async (event) => {
  const slug = getRouterParam(event, 'slug') ?? ''

  // Decoded before the check so an encoded traversal (`%2e%2e`) cannot walk off /media.
  if (!slug || decodeURIComponent(slug).includes('..')) {
    throw createError({ statusCode: 400, statusMessage: 'Invalid media path' })
  }

  const path = `/media/${slug}`
  const commands = processingCommands(getRequestURL(event).searchParams)

  if (commands === null) {
    throw createError({ statusCode: 400, statusMessage: 'Unsupported image command' })
  }

  if (usesSnapshot()) {
    const media = await readMedia(`/api${path}${commands ? `?${commands}` : ''}`)
    if (!media) throw createError({ statusCode: 404, statusMessage: 'Not in the snapshot' })
    setResponseHeader(event, 'Content-Type', media.type)
    setResponseHeader(event, 'Cache-Control', 'public, max-age=3600')
    return media.body
  }

  return proxyRequest(event, `${cmsBaseUrl()}${path}${sign(path, commands)}`, {
    onResponse(event, response) {
      // Cloudflare caches an .mp4 as it does a picture, but only for two hours unless it is told. A video is
      // by far the heaviest thing here, so it keeps one for a month; a new upload has an address of its own.
      if (response.ok && /\.mp4$/i.test(slug)) {
        setResponseHeader(event, 'Cache-Control', 'public, max-age=86400, s-maxage=2592000')

        // proxyRequest leaves the length out. Without it Cloudflare answers a request for a part of the file with
        // all of it, and Safari does not play a video from a server that cannot send parts.
        const length = response.headers.get('content-length')
        if (length && !response.headers.get('content-encoding')) setResponseHeader(event, 'Content-Length', Number(length))
      }
    },
  })
})
