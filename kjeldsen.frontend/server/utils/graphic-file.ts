import type { H3Event } from 'h3'
import { cmsBaseUrl } from './delivery'
import { isGuid } from './guid'

/**
 * Fetches a Generated Graphics item's social card from the CMS (GeneratedGraphicsFileController):
 * `/media/card/<key>.jpg`. The key comes off the route as `<key>.jpg` and must be a bare GUID, so
 * nothing but that file can be reached through it.
 */
export async function fetchGraphicCard(event: H3Event): Promise<Response> {
  const key = (getRouterParam(event, 'key') ?? '').replace(/\.jpg$/i, '')

  if (!isGuid(key)) {
    throw createError({ statusCode: 404, statusMessage: 'No such graphic' })
  }

  const upstream = await fetch(`${cmsBaseUrl()}/media/card/${key}.jpg`)
  if (!upstream.ok) {
    throw createError({ statusCode: upstream.status === 404 ? 404 : 502, statusMessage: 'No such graphic' })
  }

  return upstream
}
