import type { ChildSummary } from '~~/types/content'

/**
 * The children of a container page, as listing summaries, newest first.
 *
 * One composable rather than a fetch at each call site because the home page and the listing page
 * both ask for the same children under the same key, and Nuxt refuses to share a key between two
 * calls whose handlers differ. Here they cannot.
 */
export function useChildren(path: string | null | undefined) {
  const key = `children:${path ?? ''}`
  const event = useRequestEvent()

  return useAsyncData<ChildSummary[]>(
    key,
    async () => {
      if (!path) return []
      // A listing that came back empty - or not at all - may only mean the CMS is still rebuilding
      // its index after a deploy (server/utils/children.ts). The page is rendered as it is, but
      // kept out of the output cache, so the next request asks again instead of serving an empty
      // blog for an hour.
      const uncached = () => {
        if (import.meta.server && event) event.context.outputCache = 'bypass'
      }
      try {
        const children = await $fetch<ChildSummary[]>('/api/content-children', { query: { path } })
        if (!children.length) uncached()
        return children
      } catch (error) {
        uncached()
        throw error
      }
    },
    { default: () => [], deep: false }
  )
}
