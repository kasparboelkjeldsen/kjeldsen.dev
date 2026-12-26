/**
 * Image URL helpers.
 *
 * CMS media is addressed `/api/media/...` and resized by width through that route, which signs the
 * request (server/utils/media.ts). Widths stop at 2000, the largest the route will sign.
 */
/** Every CMS image is asked for as WebP: ImageSharp re-encodes on the way out, at a third of the bytes. */
export const FORMAT = 'format=webp'

export function withWidth(url: string, width: number): string {
  return `${url}${url.includes('?') ? '&' : '?'}width=${width}&${FORMAT}`
}

export function cmsSrcset(url: string, widths: number[] = [800, 1200, 1600, 2000]): string {
  return widths.map((w) => `${withWidth(url, w)} ${w}w`).join(', ')
}
