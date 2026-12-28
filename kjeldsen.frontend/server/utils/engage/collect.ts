import { cmsBaseUrl } from '../delivery'
import type { EngageCollectBatch } from '~~/types/engage'

/**
 * Files what a page measured against its pageview, through the site's own collect endpoint on the CMS
 * (kjeldsen.backend/code/engage/Api/HeadlessPageDataController.cs).
 *
 * What is left out stays as it was. Single events come this way too, and not through Engage's own
 * page event endpoint: that one files a time and a scroll depth of zero along with the event, and
 * they replace what the page had measured.
 */
export async function collect(visitorId: string, batch: Partial<EngageCollectBatch> & { pageviewId: string }): Promise<void> {
  await $fetch(`${cmsBaseUrl()}/umbraco/engageextensions/pagedata/collect`, {
    method: 'POST',
    headers: { 'Api-Key': useRuntimeConfig().deliveryKey ?? '', 'Content-Type': 'application/json' },
    body: {
      pageViewGuid: batch.pageviewId,
      externalVisitorId: visitorId,
      version: '5',
      timeOnPage: batch.timeOnPage ?? null,
      scrollDepth: batch.scrollDepth ?? null,
      links: batch.links ?? [],
      events: batch.events ?? [],
      videos: [],
      umbracoForms: [],
      serverReceivedAt: new Date().toISOString(),
    },
  }).catch((e) => console.warn('[engage] collect failed', e))
}
