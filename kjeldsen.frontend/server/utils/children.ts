import { getContent20 } from '../delivery-api'
import type { SeoCompositionContentPropertiesModel, WriterContentPropertiesModel } from '../delivery-api'
import { deliveryClient } from './delivery'
import { pathKey } from './cache/keys'
import { cached } from './cache/store'
import { posterFor, redrawn } from './recast'
import { readSnapshot, usesSnapshot } from './snapshot'
import { generatedGraphicOf } from '~~/shared/graphics'
import type { ChildSummary, WithCacheKeys } from '~~/types/content'

/** What the `fields`/`expand` below actually ask for, which the generated union cannot express. */
type CardProperties = Partial<SeoCompositionContentPropertiesModel> &
  WithCacheKeys & {
    /** Added with the theatre's blocks, so the generated models do not have it yet. */
    poster?: string | null
    writer?: Array<{ name?: string | null; properties?: WriterContentPropertiesModel | null }> | null
  }

/**
 * Children of a content item, projected to card summaries, newest first.
 *
 * One delivery request whatever the count (`fetch=children:<path>`), cached under every child's
 * cache keys and the container's path, so publishing, unpublishing or adding a post drops it.
 * Shared by the listing endpoint and the feed.
 *
 * An empty list is handed back but never cached. After a backend deploy Umbraco rebuilds its
 * search index for a couple of minutes, and a children query answers 200 with no items while it
 * does; cached, that would be an hour of an empty blog. The same goes for a path that has no
 * children because it is not a page - nothing to remember, and nothing an arbitrary `?path=` can
 * fill the cache with. Callers that cache further up (the output cache, the feed's Cache-Control)
 * treat an empty list the same way.
 */
export async function loadChildren(path: string): Promise<ChildSummary[]> {
  return cached(`children:${path}`, async () => {
    if (usesSnapshot()) {
      const kept = (await readSnapshot<ChildSummary[]>('children', path)) ?? []
      for (const child of kept) child.poster = posterFor(child.path, child.poster)
      const shown = kept.map((child) => ({ ...child, graphic: redrawn(child.graphic) }))
      return { value: shown, keys: [pathKey(path), 'children:*'], store: kept.length > 0 }
    }

    const { data, error, response } = await getContent20({
      client: deliveryClient(),
      query: {
        fetch: `children:${path}`,
        // Only the take window: the real ordering happens below. The delivery API sorts on built-in
        // fields only, and a post's date is a property.
        sort: ['updateDate:desc'],
        take: 100,
        // Named rather than `$all`: everything else on a blog post is its block grid.
        fields: 'properties[seoTitle,seoDescription,seoPublishingDate,seoListImage,writer,poster]',
        // A content picker is a reference until expanded, and the author's name lives on the writer.
        expand: 'properties[writer]',
      },
    })

    if (error || !data) {
      console.error(`[content-children] ${response?.status} for path "${path}"`, error)
      throw createError({ statusCode: 502, statusMessage: 'Failed to fetch children' })
    }

    // `children:*` is on every listing: a purge drops all listings, because the container's own
    // key is not on the children it returns and a listing is one cheap call to rebuild.
    const keys = new Set<string>([pathKey(path), `children:${path}`, 'children:*'])

    const summaries = (data.items ?? [])
      .map((item): ChildSummary => {
        const props = (item.properties ?? {}) as CardProperties
        const media = props.seoListImage?.[0]
        const graphic = generatedGraphicOf(media)
        const image = graphic ? null : media

        for (const key of props.cacheKeys ?? []) keys.add(key)
        keys.add(`content-${item.id}`)

        return {
          id: item.id,
          name: item.name ?? null,
          contentType: item.contentType,
          path: item.route?.path ?? null,
          updateDate: item.updateDate,
          title: props.seoTitle || null,
          description: props.seoDescription || null,
          date: props.seoPublishingDate || null,
          authors: (props.writer ?? [])
            .map((w) => w.properties?.writerName || w.name || '')
            .filter(Boolean),
          image: image?.url ? { url: image.url, width: image.width ?? null, height: image.height ?? null } : null,
          graphic: redrawn(graphic),
          poster: posterFor(item.route?.path, props.poster),
        }
      })
      // Newest first, on the date an editor set. `updateDate` is the fallback so children without a
      // publishing date - or a whole container of them, like writers - keep a stable order instead of
      // collapsing to one value.
      .sort((a, b) => published(b) - published(a))

    return { value: summaries, keys: [...keys], store: summaries.length > 0 }
  })
}

function published(child: ChildSummary): number {
  return Date.parse(child.date ?? child.updateDate) || 0
}
