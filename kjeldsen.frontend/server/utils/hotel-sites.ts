import type { H3Event } from 'h3'
import { HOTEL_SITE_HEADERS } from '~~/shared/hotel-sites'

/** The answer to anything asked of the hotels that is not one of their files: plain text, never a page of this site. */
export function noSuchHotelPage(event: H3Event): string {
  setResponseHeaders(event, { ...HOTEL_SITE_HEADERS, 'Content-Type': 'text/plain; charset=utf-8', 'Cache-Control': 'no-store' })
  setResponseStatus(event, 404)
  return 'There is no such page in this copy of the hotel.'
}
