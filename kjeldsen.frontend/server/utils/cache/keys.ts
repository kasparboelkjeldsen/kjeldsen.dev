import type { PageContent, WithCacheKeys } from '~~/types/content'

/**
 * The cache key for where a document lives: `path:/blog/a-post`, `path:/` for the root. One
 * spelling whatever the caller holds - with or without slashes at either end - so a purge by path
 * drops the page and the listing under it alike.
 */
export function pathKey(path: string): string {
  return `path:/${path.replace(/^\/+|\/+$/g, '')}`
}

/**
 * What a page payload depends on: the keys the CMS put on it (its own document and everything it
 * references), plus the path, so a purge can also address a page by where it lives.
 */
export function cacheKeysOf(content: PageContent, path: string): string[] {
  const props = content.properties as WithCacheKeys | null
  return [...(props?.cacheKeys ?? []), `content-${content.id}`, pathKey(path)]
}
