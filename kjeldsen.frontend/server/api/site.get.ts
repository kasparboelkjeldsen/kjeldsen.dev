import { getContentItemById20, getContentItemByPath20 } from '../delivery-api'
import { deliveryClient } from '../utils/delivery'
import { cacheKeysOf } from '../utils/cache/keys'
import { cached } from '../utils/cache/store'
import { sendJson } from '../utils/compress'
import { readSnapshot, usesSnapshot } from '../utils/snapshot'
import type { PageContent } from '~~/types/content'
import type { SiteSettings } from '~~/types/site'

/**
 * What is around every page: the navigation and what the footer says.
 *
 * It lives on the site's root document, which is not a page and has no address of its own
 * (knowledge/umbracommandments.md, IX). The front page says which root it is under, so no id is
 * written down here. No Engage and nothing personal: the answer is the same for everybody, and is
 * dropped when the CMS purges the root, the front page or anything either of them points at.
 */
export default defineEventHandler(async (event) => {
  const site = await cached('site', async () => {
    if (usesSnapshot()) {
      const kept = await readSnapshot<SiteSettings>('content', '_site')
      if (!kept) throw createError({ statusCode: 404, statusMessage: 'Not in the snapshot' })
      return { value: kept, keys: [] }
    }

    const client = deliveryClient()
    const home = found('front page', await getContentItemByPath20({ client, path: { path: '' } }))
    const rootId = home.route.startItem.id
    const root = rootId === home.id ? home : found('root', await getContentItemById20({ client, path: { id: rootId } }))

    const { links, footerLinks, footerText } = root.properties as Partial<SiteSettings>
    return {
      value: { links: links ?? [], footerLinks: footerLinks ?? [], footerText: footerText ?? '' } satisfies SiteSettings,
      keys: [...new Set([...cacheKeysOf(home, ''), ...cacheKeysOf(root, '')])],
    }
  })

  return sendJson(event, site)
})

function found(what: string, { data, error, response }: { data?: PageContent; error?: unknown; response?: Response }): PageContent {
  if (data && !error) return data
  console.error(`[site] ${response?.status} for the ${what}`, error)
  throw createError({ statusCode: 502, statusMessage: 'Failed to fetch the site' })
}
