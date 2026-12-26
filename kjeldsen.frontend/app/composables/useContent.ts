import type { ApiLinkModel, NavigationCompositionContentPropertiesModel } from '~~/server/delivery-api'
import type { PageContent } from '~~/types/content'
import type { EngageInfo } from '~~/types/engage'

/** What the content route answers with: the page, plus what Engage made of the request. */
export type ContentResponse = PageContent & { engage?: EngageInfo }

/** Normalises a route or slug into the path form the delivery API expects: no leading or trailing slash. */
export function toContentPath(slug: string | string[] | undefined | null): string {
  const parts = Array.isArray(slug) ? slug : [slug]
  return parts.filter(Boolean).join('/').replace(/^\/+|\/+$/g, '')
}

interface ContentOptions {
  /**
   * The document is being fetched for the chrome around a page - the navigation, say - not as the
   * page the visitor is on. The content route then leaves Engage out of it: no pageview, no segment.
   */
  chrome?: boolean
}

/**
 * Fetches one content item by path.
 *
 * Keyed on the path (and on whether it is a chrome fetch), so two components asking for the same
 * document share one request. On `/` the page's own fetch and the navigation's fetch of the root
 * document are two requests on purpose: only one of them is a pageview.
 *
 * Goes through the request-aware fetch rather than a bare `$fetch`, because the content route is
 * where the visitor's segment is resolved: during server rendering the browser's cookie, user
 * agent and referrer have to reach it, and a bare `$fetch` on the server carries none of that.
 * Nothing comes back the other way - the route sets no cookie; the visitor cookie is set by the
 * pageview registration the browser makes itself (server/api/engage/pageview.post.ts).
 */
export function useContentByPath(path: string, options: ContentOptions = {}) {
  const requestFetch = useRequestFetch()
  const engage = useEngageInfo()
  const chrome = options.chrome === true

  const result = useAsyncData<ContentResponse>(
    `content:${chrome ? 'chrome:' : ''}${path}`,
    () => requestFetch<ContentResponse>('/api/content', { query: chrome ? { path, chrome: '1' } : { path } }),
    { deep: false }
  )

  if (!chrome) {
    // Only the segment comes from the page; the pageview id is set by the client plugin once it
    // has registered the view, and must not be wiped by a later refresh of this data.
    watch(
      () => result.data.value?.engage?.segment,
      (segment) => {
        engage.value = { ...engage.value, segment: segment ?? null }
      },
      { immediate: true }
    )
  }

  return result
}

/** The current route's content. */
export function usePageContent() {
  const route = useRoute()
  return useContentByPath(toContentPath(route.params.slug as string | string[]))
}

/** The home page's Site tab: what the footer says, and where it points besides the navigation. */
type SiteProperties = Partial<NavigationCompositionContentPropertiesModel> & { footerLinks?: ApiLinkModel[] | null; footerText?: string | null }

/** What is around every page, which is on the root document rather than behind an endpoint of its own. */
export async function useNavigation() {
  const { data } = await useContentByPath('', { chrome: true })
  const site = computed(() => (data.value?.properties ?? {}) as SiteProperties)
  return {
    links: computed(() => site.value.links ?? []),
    footerLinks: computed(() => site.value.footerLinks ?? []),
    footerText: computed(() => site.value.footerText ?? ''),
  }
}
