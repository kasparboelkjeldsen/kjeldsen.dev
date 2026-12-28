import { isCrossSite } from '../../utils/auth'
import { isGuid } from '../../utils/guid'
import { engageEnabled } from '../../utils/engage/client'
import { collect } from '../../utils/engage/collect'
import { readVisitor } from '../../utils/engage/visitor'
import type { EngageCollectBatch } from '~~/types/engage'

/**
 * Engagement data for one pageview - time on page, scroll depth, outbound clicks, queued events -
 * sent by the client plugin whenever the page is left, also for another tab.
 *
 * Forwarded to the site's own collect endpoint on the CMS
 * (kjeldsen.backend/code/engage/Api/HeadlessPageDataController.cs), which files it as client-side
 * data against the pageview, the same way Engage's own tracking script does for a rendered page.
 * Engage's stock headless API has no equivalent for these measurements, only for single events.
 *
 * The visitor id is taken from the cookie here, never from the client. Only this site's own
 * pages may call it.
 */
export default defineEventHandler(async (event) => {
  if (isCrossSite(event)) throw createError({ statusCode: 403, statusMessage: 'Forbidden' })

  const visitorId = readVisitor(event)
  const batch = await readBody<Partial<EngageCollectBatch>>(event)

  if (!engageEnabled() || !visitorId || !isGuid(batch?.pageviewId)) {
    setResponseStatus(event, 204)
    return null
  }

  // Fire and forget from the client's point of view; a lost batch is a lost batch.
  await collect(visitorId, { ...batch, pageviewId: batch.pageviewId })

  setResponseStatus(event, 204)
  return null
})
