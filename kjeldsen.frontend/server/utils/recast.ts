import { stripMarks } from '~~/shared/text'
import type { AnyBlock, GridItem, PageContent } from '~~/types/content'
import { gridOf } from '~~/types/content'
import type { FigureName } from '~/theatre/figures'
import { GENERATED_GRAPHICS, type GeneratedGraphic } from '~~/shared/graphics'
import { DRAWINGS } from './drawings'
import { POSTERS, RECIPES } from './recipes'

/**
 * Old parts, new roles.
 *
 * Pages written before the paper theatre are made of headings, rich text and spotlights. This makes the
 * theatre's blocks out of them as they come from the delivery API, by the recipes in recipes.ts. Nothing is
 * written back: the content in Umbraco stays what it was, and RECAST=0 shows the pages without any of it.
 *
 * Every step is allowed to fail. A block an editor has removed, changed the type of or emptied is not what
 * the step was written for, and is then left the way it came.
 */
export type Step =
  | { make: 'act'; of: string; figure?: FigureName }
  | { make: 'epigraph'; of: string; before?: string }
  | { make: 'entry' | 'programme'; of: string }
  | { make: 'aside'; of: string; tone: 'note' | 'direction' | 'warning' }
  | { make: 'cutOut'; of: string; figure?: FigureName; paper?: 'sky' | 'rose' | 'blush' | 'gold' | 'white'; span?: number }
  | { make: 'ticket'; of: string; heading?: string; figure?: FigureName }
  | { make: 'portrait'; opening: string; heading: string; text: string; image: string }
  | { make: 'nothing'; of: string }

type Item = GridItem
type Props = Record<string, unknown>

const on = () => process.env.RECAST !== '0'
const rich = (markup: string) => ({ markup, blocks: [] })
const markupOf = (value: unknown) => (value as { markup?: string } | null | undefined)?.markup?.trim() ?? ''
const plain = (html: string) => html.replace(/<[^>]*>/g, '').replace(/&nbsp;/g, ' ').replace(/&amp;/g, '&').trim()
const LINK = /<a\b[^>]*\bhref="([^"]+)"[^>]*>([\s\S]*?)<\/a>/

export function recastContent<T extends PageContent>(original: T): T {
  const page = on() ? redrawIn(original) : original
  const steps = on() ? RECIPES[page.route?.path ?? ''] : undefined
  const grid = gridOf(page)
  if (!steps || !grid) return page

  let items = [...grid.items]
  for (const step of steps) items = apply(items, step) ?? items
  return { ...page, properties: { ...page.properties, grid: { ...grid, items } } } as T
}

export function posterFor(path: string | null | undefined, own?: string | null): string | null {
  return own || (on() && path ? (POSTERS[path] ?? null) : null)
}

/** The redrawn version of one of the blog's animated drawings, as long as it still is the one that was redrawn. */
function redrawingOf(id: unknown, updateDate: unknown) {
  const drawing = typeof id === 'string' ? DRAWINGS[id] : undefined
  return drawing && Date.parse(drawing.of) === Date.parse(String(updateDate)) ? drawing : undefined
}

/** A listing's copy of the drawing, which has been read off its media item already. */
export function redrawn(graphic: GeneratedGraphic | null): GeneratedGraphic | null {
  const drawing = on() && graphic ? redrawingOf(graphic.id, graphic.updateDate) : undefined
  return graphic && drawing ? { ...graphic, svg: drawing.svg, script: graphic.script && drawing.script } : graphic
}

/** The same for every drawing on a page, wherever it was picked. What holds none is handed back as it is. */
function redrawIn<T>(value: T): T {
  if (Array.isArray(value)) {
    const made = value.map(redrawIn)
    return made.some((v, i) => v !== value[i]) ? (made as T) : value
  }
  if (!value || typeof value !== 'object') return value

  const media = value as { id?: unknown; mediaType?: unknown; properties?: { updateDate?: unknown } | null }
  if (media.mediaType === GENERATED_GRAPHICS) {
    const drawing = redrawingOf(media.id, media.properties?.updateDate)
    return drawing ? { ...value, properties: { ...media.properties, svg: drawing.svg, script: drawing.script } } : value
  }

  let made = value
  for (const [key, held] of Object.entries(value)) {
    const next = redrawIn(held)
    if (next !== held) made = { ...made, [key]: next }
  }
  return made
}

function apply(items: Item[], step: Step): Item[] | null {
  const find = (id: string, type?: string) => {
    const item = items.find((i) => i.content?.id === id)
    return item && (!type || item.content.contentType === type) ? item : undefined
  }
  const propsOf = (item: Item) => (item.content.properties ?? {}) as Props
  const swap = (old: Item, contentType: string, properties: Props, changes: Partial<Item> = {}) =>
    items.map((i) => (i === old ? { ...i, ...changes, content: { contentType, id: old.content.id, properties } as AnyBlock } : i))

  if (step.make === 'portrait') {
    const [opening, heading, text, image] = [find(step.opening, 'rteBlock'), find(step.heading, 'headerBlock'), find(step.text, 'rteBlock'), find(step.image, 'imageBlock')]
    if (!opening || !heading || !text || !image) return null

    // "Name. Danish. This, that, the other." - then what the hero keeps.
    const markup = markupOf(propsOf(opening).richText)
    const cut = markup.indexOf('</p>') + 4
    const [name, ...facts] = plain(markup.slice(0, cut)).split(/\.\s+|\.$/).filter(Boolean)
    const rest = markup.slice(cut).trim()
    if (cut < 4 || !name || !rest) return null
    const labels = facts.flatMap((f) => f.split(/,\s*/)).map((l) => l.charAt(0).toUpperCase() + l.slice(1))

    const title = stripMarks(propsOf(heading).headerTitle as string)
    items = swap(opening, 'rteBlock', { richText: rich(rest) })
    items = swap(heading, 'portraitBlock', {
      image: propsOf(image).image,
      who: name,
      labels: labels.join('\n'),
      text: rich(`<h3>${title}</h3>${markupOf(propsOf(text).richText)}`),
    })
    return items.filter((i) => i !== text && i !== image)
  }

  const item = find(step.of)
  if (!item) return null
  const p = propsOf(item)
  const type = item.content.contentType
  const spotlight = type === 'spotlightBlock' ? { title: (p.header as string) ?? '', markup: markupOf(p.text) } : null

  switch (step.make) {
    case 'nothing':
      return items.filter((i) => i !== item)

    case 'act':
      return type === 'headerBlock' ? swap(item, 'actBlock', { title: p.headerTitle, figure: step.figure }) : null

    case 'epigraph': {
      const quote = type === 'rteBlock' && /^<blockquote>([\s\S]*)<\/blockquote>$/.exec(markupOf(p.richText))
      if (!quote) return null
      items = swap(item, 'lineBlock', { look: 'epigraph', text: rich(quote[1]!) })
      const line = items.find((i) => i.content.id === step.of)!
      const place = step.before ? items.findIndex((i) => i.content.id === step.before) : -1
      if (place < 0) return items
      const others = items.filter((i) => i !== line)
      others.splice(others.findIndex((i) => i.content.id === step.before), 0, line)
      return others
    }

    case 'entry': {
      if (!spotlight) return null
      // 'Hovedløst (Danish for "headless")': the word, and what the dictionary says of it.
      const [, word, kind] = /^(.*?)\s*(?:\((.*)\))?$/.exec(spotlight.title) ?? []
      return swap(item, 'entryBlock', { word, kind: kind ?? null, text: rich(spotlight.markup) })
    }

    case 'programme':
      return spotlight && swap(item, 'programmeBlock', { title: spotlight.title, text: rich(spotlight.markup) })

    case 'aside':
      return spotlight && swap(item, 'asideBlock', { title: spotlight.title, text: rich(spotlight.markup), tone: step.tone })

    case 'cutOut':
      return (
        spotlight &&
        swap(item, 'cutOutBlock', { title: spotlight.title, text: rich(spotlight.markup), figure: step.figure, paper: step.paper }, step.span ? { columnSpan: step.span } : {})
      )

    case 'ticket': {
      // The link becomes the ticket's. On a line of its own it leaves the text; inside a sentence its words stay.
      const markup = spotlight?.markup ?? (type === 'rteBlock' ? markupOf(p.richText) : '')
      const link = LINK.exec(markup)
      if (!link) return null
      const alone = new RegExp(String.raw`(?:<br\s*/?>\s*)*(?:<p>\s*)?${escape(link[0])}\s*</p>\s*$`)
      const text = (spotlight && alone.test(markup) ? markup.replace(alone, (end) => (/^<p>/.test(end) ? '' : '</p>')) : markup.replace(link[0], link[2]!)).replace(/<p>\s*<\/p>/g, '')

      const heading = step.heading ? find(step.heading, 'headerBlock') : undefined
      if (step.heading && !heading) return null
      const url = link[1]!
      const linkText = plain(link[2]!)
      const made = swap(item, 'ticketBlock', {
        title: heading ? propsOf(heading).headerTitle : spotlight?.title,
        text: rich(text),
        link: [url.startsWith('/') ? { url: null, title: linkText, route: { path: url } } : { url, title: linkText, route: null }],
        linkText,
        image: p.iconImage ?? null,
        figure: step.figure,
      })
      return heading ? made.filter((i) => i !== heading) : made
    }
  }
}

function escape(text: string): string {
  return text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
}
