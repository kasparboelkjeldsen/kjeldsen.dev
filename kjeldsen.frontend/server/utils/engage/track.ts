import { postAnalyticsPageviewTrackpageviewServer } from '../../engage-api'
import { engageClient, engageEnabled, engageRefused } from './client'
import type { VisitorRequest } from './request'

export interface TrackedPageview {
  visitorId: string
  pageviewId: string
}

/**
 * Registers one pageview with Engage, server to server.
 *
 * This is the only call that creates a pageview, and it is made exactly once per navigation, from
 * server/api/engage/pageview.post.ts - which the browser calls after the page has rendered, so
 * nothing about the page waits on it. Engage answers with the visitor id - minted when none was
 * sent - and the pageview id the client uses to attach engagement data later.
 *
 * Never rejects: a refusal or a failure resolves to null. Behind Front Door the call has been
 * measured at over a second on a cold backend.
 */
export function trackPageview(req: VisitorRequest, visitorId: string | null): Promise<TrackedPageview | null> {
  if (!engageEnabled()) return Promise.resolve(null)

  return postAnalyticsPageviewTrackpageviewServer({
    client: engageClient(),
    headers: visitorId ? { 'External-Visitor-Id': visitorId } : undefined,
    body: {
      url: req.url,
      referrerUrl: req.referrer,
      browserUserAgent: req.userAgent,
      remoteClientAddress: req.ip,
      // No `headers` string, on purpose. Engage's headless request wrapper clears every header
      // on the underlying request when one is supplied - Host included - and the site's own
      // register controller (which the backend rewrites this call to) then reads the Umbraco
      // context and dies on the missing host. The visitor's language is lost to the pageview;
      // the pageview is not.
      userIdentifier: '',
    },
  })
    .then(({ data, error, response }) => {
      if (response?.status === 402) {
        engageRefused()
        return null
      }
      // Engage no longer knows this visitor: it deletes old ones, and a cookie lives a year. Without
      // this they would be refused on every page until the cookie ran out. They start over.
      if (response?.status === 404 && visitorId) return trackPageview(req, null)
      if (error || !data?.externalVisitorId || !data.pageviewId) {
        console.warn('[engage] pageview not registered', response?.status, error)
        return null
      }
      return { visitorId: data.externalVisitorId, pageviewId: data.pageviewId }
    })
    .catch((e) => {
      console.warn('[engage] pageview error', e)
      return null
    })
}
