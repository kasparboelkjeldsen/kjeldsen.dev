import type { H3Event } from 'h3'
import type { VoteResults } from '~~/shared/human-vote'
import { cmsBaseUrl } from './delivery'
import { clientIp } from './engage/request'
import { snapshotVote, usesSnapshot } from './snapshot'

/**
 * Calls to the backend's Human Vote endpoints. The browser never talks to them itself: they want the
 * delivery key, and this is the only side that knows whose call it is.
 */
export async function humanVote<T>(poll: string, path: 'results' | 'pair' | 'vote', body?: unknown): Promise<T> {
  // Without the CMS nothing is voted on: the kept results, and pairs whose votes go nowhere.
  if (usesSnapshot()) return (await snapshotVote(poll, path)) as T

  return await $fetch<T>(`${cmsBaseUrl()}/api/human-vote/${poll}/${path}`, {
    method: body === undefined ? 'GET' : 'POST',
    body: body as Record<string, unknown> | undefined,
    headers: { 'Api-Key': useRuntimeConfig().deliveryKey ?? '' },
    timeout: 5000,
    retry: 0,
  })
}

/** The poll in the URL, or a 404 for anything that could not be one. */
export function pollOf(event: H3Event): string {
  const poll = getRouterParam(event, 'poll') ?? ''
  if (!/^[a-z0-9-]{1,40}$/.test(poll)) throw createError({ statusCode: 404, statusMessage: 'No such poll' })
  return poll
}

/** The backend's refusal as this app's own; anything else is the backend being away. */
export function asVoteError(error: unknown): Error {
  const status = (error as { statusCode?: number })?.statusCode
  if (status === 400 || status === 404) return createError({ statusCode: status, statusMessage: status === 400 ? 'That pair is no longer open' : 'No such poll' })
  console.warn('[human-vote]', (error as Error)?.message)
  return createError({ statusCode: 503, statusMessage: 'The vote is not available right now' })
}

/**
 * The results, asked for at most every other second however many readers have the table open. Forgotten when
 * a vote goes through here, so a voter always sees their own.
 */
const KEEP_MS = 2000
const kept = new Map<string, { until: number; results: Promise<VoteResults> }>()

export function voteResults(poll: string): Promise<VoteResults> {
  const now = Date.now()
  const entry = kept.get(poll)
  if (entry && entry.until > now) return entry.results

  const results = humanVote<VoteResults>(poll, 'results')
  // Only polls that exist are kept, or made-up names would fill the map.
  results.then(
    () => {},
    () => kept.delete(poll)
  )
  kept.set(poll, { until: now + KEEP_MS, results })
  return results
}

export function forgetResults(poll: string): void {
  kept.delete(poll)
}

/**
 * A brake on scripts, not on readers: 200 calls per address in ten minutes, which an office behind one
 * address stays under. Kept in memory for those ten minutes and written nowhere.
 */
const WINDOW_MS = 10 * 60 * 1000
const MAX_CALLS = 200
const calls = new Map<string, { count: number; until: number }>()

export function brake(event: H3Event): void {
  const now = Date.now()
  if (calls.size > 5000) {
    for (const [ip, c] of calls) if (c.until <= now) calls.delete(ip)
  }

  // Cloudflare says who is calling in a header of its own; X-Forwarded-For starts with whatever the caller sent.
  const ip = clientIp(getHeader(event, 'cf-connecting-ip') ?? getRequestIP(event, { xForwardedFor: true }))
  const mine = calls.get(ip)
  if (!mine || mine.until <= now) {
    calls.set(ip, { count: 1, until: now + WINDOW_MS })
    return
  }
  if (++mine.count > MAX_CALLS) {
    setResponseHeader(event, 'Retry-After', Math.ceil((mine.until - now) / 1000))
    throw createError({ statusCode: 429, statusMessage: 'Too many votes in a short time' })
  }
}
