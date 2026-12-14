import { timingSafeEqual } from 'node:crypto'
import type { H3Event } from 'h3'

/**
 * True when `sent` is the delivery API key.
 *
 * The CMS proves itself to this app with the one secret both already hold: the purge endpoint and
 * the block preview each take it in a header of their own.
 */
export function hasDeliveryKey(sent: string | undefined): boolean {
  const expected = useRuntimeConfig().deliveryKey
  if (!expected || !sent) return false

  // Same length first: timingSafeEqual throws rather than returning false on a length mismatch.
  const a = Buffer.from(sent)
  const b = Buffer.from(expected)
  return a.length === b.length && timingSafeEqual(a, b)
}

/**
 * True when a browser says the request was made by a page on another origin.
 *
 * For the routes only this site's own pages call. `Sec-Fetch-Site` is the browser's own account of
 * where a request came from and cannot be set by a script; `Origin` is the older equivalent. A
 * request with neither - an old browser, a privacy proxy that strips them - is let through, so
 * this keeps other sites' pages out without turning a real visitor away.
 */
export function isCrossSite(event: H3Event): boolean {
  const site = getHeader(event, 'sec-fetch-site')
  if (site) return site !== 'same-origin'

  const origin = getHeader(event, 'origin')
  if (!origin) return false

  // Behind Front Door the Host header is the app's internal name, so the public host is also
  // taken from the forwarded header and from the configured site URL.
  const hosts = [
    getHeader(event, 'host'),
    getHeader(event, 'x-forwarded-host'),
    hostOf(useRuntimeConfig().public.siteUrl),
  ].filter(Boolean)
  return !hosts.includes(hostOf(origin))
}

function hostOf(url: string): string | null {
  try {
    return new URL(url).host
  } catch {
    return null
  }
}
