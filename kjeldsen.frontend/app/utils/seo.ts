import { stripMarks } from '~~/shared/text'
import { gridOf, heroOf, type PageContent } from '~~/types/content'

/**
 * A meta description for a page whose SEO tab has none: what its hero says, or else the first paragraph of its
 * first rich text block, as plain text, cut at a word boundary.
 */
const MAX = 160

export function describe(content: PageContent | null | undefined): string | undefined {
  const lede = heroOf(content)?.properties?.lede as { markup?: string } | null | undefined
  const texts = (gridOf(content)?.items ?? []).map((item) =>
    item.content?.contentType === 'rteBlock' ? (item.content.properties as { richText?: { markup?: string } | null } | undefined)?.richText?.markup : ''
  )
  for (const markup of [lede?.markup, ...texts]) {
    if (!markup) continue
    const plain = markup
      .replace(/<[^>]+>/g, ' ')
      .replace(/&nbsp;/g, ' ')
      .replace(/&amp;/g, '&')
    const text = stripMarks(plain).replace(/\s+/g, ' ').trim()
    if (!text) continue
    if (text.length <= MAX) return text
    const cut = text.slice(0, MAX)
    return `${cut.slice(0, Math.max(cut.lastIndexOf(' '), 80))}…`
  }
  return undefined
}

/**
 * The one address a page is known by, for `rel=canonical`: the site URL and the page's own path,
 * never the query string. The output cache serves the same HTML whatever the query
 * (server/utils/cache/output.ts), so `/blog/?x=1` and `/blog/` are one page and say so.
 */
export function canonicalUrl(siteUrl: string, path: string | null | undefined): string {
  const clean = `/${(path ?? '').split(/[?#]/)[0]!.replace(/^\/+/, '')}`
  return `${siteUrl.replace(/\/+$/, '')}${clean}`
}
