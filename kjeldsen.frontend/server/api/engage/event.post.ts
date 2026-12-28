import { isCrossSite } from '../../utils/auth'
import { isGuid } from '../../utils/guid'
import { engageEnabled } from '../../utils/engage/client'
import { collect } from '../../utils/engage/collect'
import { readVisitor } from '../../utils/engage/visitor'
import type { EngageEvent } from '~~/types/engage'

/**
 * One custom event, tracked immediately.
 *
 * The pageview id ties it to the page; the visitor id, from the cookie, lets Engage update the
 * visitor's in-memory profile straight away so a goal or score can affect the next page. Only
 * this site's own pages may call it.
 */
export default defineEventHandler(async (event) => {
  if (isCrossSite(event)) throw createError({ statusCode: 403, statusMessage: 'Forbidden' })

  const visitorId = readVisitor(event)
  const body = await readBody<Partial<EngageEvent>>(event)

  if (!engageEnabled() || !visitorId || !isGuid(body?.pageviewId) || !body.category) {
    setResponseStatus(event, 204)
    return null
  }

  await collect(visitorId, {
    pageviewId: body.pageviewId,
    events: [
      {
        category: String(body.category).slice(0, 200),
        action: String(body.action ?? '').slice(0, 200),
        label: String(body.label ?? '').slice(0, 200),
        timestamp: Math.floor(Date.now() / 1000),
      },
    ],
  })

  setResponseStatus(event, 204)
  return null
})
