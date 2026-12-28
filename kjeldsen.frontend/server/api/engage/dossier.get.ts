import { isCrossSite } from '../../utils/auth'
import { cmsBaseUrl } from '../../utils/delivery'
import { looksAway, readVisitor } from '../../utils/engage/visitor'
import type { VisitorDossier } from '~~/types/engage'

/**
 * The visitor's own dossier, for /usher.
 *
 * Who is asking comes from the signed cookie and nowhere else: there is no way to name another
 * visitor. Never stored anywhere on the way.
 */
export default defineEventHandler(async (event): Promise<{ state: 'filed' | 'unknown' | 'unseen'; dossier: VisitorDossier | null }> => {
  setResponseHeader(event, 'Cache-Control', 'private, no-store')
  if (isCrossSite(event)) throw createError({ statusCode: 403, statusMessage: 'Forbidden' })
  if (looksAway(event)) return { state: 'unseen', dossier: null }

  const visitorId = readVisitor(event)
  if (!visitorId) return { state: 'unknown', dossier: null }

  const res = await $fetch.raw<VisitorDossier>(`${cmsBaseUrl()}/umbraco/engageextensions/dossier`, {
    headers: { 'Api-Key': useRuntimeConfig().deliveryKey ?? '', 'External-Visitor-Id': visitorId },
    ignoreResponseError: true,
  })
  // A new visitor is in Engage's files about a minute after the first page.
  if (res.status === 404) return { state: 'unknown', dossier: null }
  if (!res.ok || !res._data) throw createError({ statusCode: 502, statusMessage: 'No answer from the CMS' })

  return { state: 'filed', dossier: res._data }
})
