import { loadChildren } from '../utils/children'
import { graphicCardUrl } from '~~/shared/graphics'
import { escapeHtml, stripMarks } from '~~/shared/text'
import type { ChildSummary } from '~~/types/content'

/**
 * The blog as RSS 2.0, at /feed.xml.
 *
 * Built from the same summaries the /blog/ listing uses, so it costs one cached delivery call and
 * is dropped by the same purge when a post is published. Each item carries the post's SEO title
 * and description, its publishing date and its author; the permalink is the guid. The picture
 * goes along as Media RSS, sized for a reader's thumbnail, so aggregators that show one have
 * something to show - not as an `<enclosure>`, which must state a byte length nobody here knows.
 * A drawing goes as its social card, since no reader shows an inline SVG.
 *
 * No `.get` in the file name: some readers and validators ask with HEAD first, and got a 404.
 */
const BLOG = '/blog/'
const TITLE = 'kjeldsen.dev'
const DESCRIPTION = 'Notes on Umbraco, headless delivery and running it cheaply on Azure, by Kaspar Boel Kjeldsen.'

export default defineEventHandler(async (event) => {
  const site = useRuntimeConfig().public.siteUrl.replace(/\/$/, '')
  const posts = (await loadChildren(BLOG)).filter((p) => p.path)

  const items = posts.map((post) => item(site, post)).join('\n')
  const newest = (posts[0] && dateOf(posts[0])) || new Date()

  const xml = `<?xml version="1.0" encoding="UTF-8"?>
<rss version="2.0" xmlns:atom="http://www.w3.org/2005/Atom" xmlns:dc="http://purl.org/dc/elements/1.1/" xmlns:media="http://search.yahoo.com/mrss/">
<channel>
<title>${escapeHtml(TITLE)}</title>
<link>${site}/</link>
<description>${escapeHtml(DESCRIPTION)}</description>
<language>en</language>
<lastBuildDate>${newest.toUTCString()}</lastBuildDate>
<atom:link href="${site}/feed.xml" rel="self" type="application/rss+xml"/>
${items}
</channel>
</rss>
`

  setResponseHeader(event, 'Content-Type', 'application/rss+xml; charset=utf-8')
  // A feed with no posts may only mean the CMS is rebuilding its index after a deploy (see
  // loadChildren, which does not cache that answer either): a reader must not hold on to it.
  setResponseHeader(event, 'Cache-Control', posts.length ? 'public, max-age=900' : 'no-store')
  return xml
})

/** A post's date, or null when neither the editor's date nor the update date parses. */
function dateOf(post: ChildSummary): Date | null {
  const date = new Date(post.date ?? post.updateDate)
  return Number.isNaN(date.getTime()) ? null : date
}

function pictureOf(post: ChildSummary): string | null {
  if (post.graphic) return graphicCardUrl(post.graphic)
  if (!post.image) return null
  return `${post.image.url}${post.image.url.includes('?') ? '&' : '?'}width=1200&format=jpg`
}

function item(site: string, post: ChildSummary): string {
  const link = `${site}${post.path}`
  const date = dateOf(post)
  const picture = pictureOf(post)
  const lines = [
    // Titles carry the site's emphasis markers; a feed reader would show them as typed.
    `<title>${escapeHtml(stripMarks(post.title ?? post.name))}</title>`,
    `<link>${link}</link>`,
    `<guid isPermaLink="true">${link}</guid>`,
    ...(date ? [`<pubDate>${date.toUTCString()}</pubDate>`] : []),
    ...(post.description ? [`<description>${escapeHtml(post.description)}</description>`] : []),
    ...post.authors.map((a) => `<dc:creator>${escapeHtml(a)}</dc:creator>`),
    ...(picture ? [`<media:content url="${escapeHtml(site + picture)}" medium="image" type="image/jpeg"/>`] : []),
  ]
  return `<item>
${lines.join('\n')}
</item>`
}
