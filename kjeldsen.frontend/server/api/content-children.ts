import { isContentPath } from '../utils/delivery'
import { loadChildren } from '../utils/children'
import { sendJson } from '../utils/compress'

/**
 * Children of a content item, for container pages: `?path=/blog/`.
 *
 * Returns the summaries `loadChildren` builds rather than the documents themselves: the full
 * documents put every child's entire block grid into the SSR payload, measured at 108KB for four
 * links on /blog/.
 */
export default defineEventHandler(async (event) => {
  const path = getQuery(event).path

  if (typeof path !== 'string' || !path || !isContentPath(path)) {
    throw createError({ statusCode: 400, statusMessage: 'Invalid path' })
  }

  const children = await loadChildren(path)
  // Empty is not cached anywhere (see loadChildren): it may only mean the CMS is not ready.
  if (!children.length) setResponseHeader(event, 'Cache-Control', 'no-store')

  return sendJson(event, children)
})
