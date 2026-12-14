/**
 * The HTTP status a failed fetch answered with, or null when it never got an answer.
 *
 * An error out of `useAsyncData` is a NuxtError wrapped around the fetch error, and which of the
 * two names carries the number has moved between releases, so both are read here, once.
 */
export function fetchStatus(error: { status?: number; statusCode?: number } | null | undefined): number | null {
  return error?.status ?? error?.statusCode ?? null
}
