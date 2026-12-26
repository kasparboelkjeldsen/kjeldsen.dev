import type { AnyBlock, GridItem, PageContent } from '~~/types/content'
import { gridOf } from '~~/types/content'
import type { FigureName } from '~/theatre/figures'
import { POSTERS, RECIPES } from './recipes'

/**
 * Old parts, new roles: the blog posts that still are what they were before the paper theatre.
 *
 * They are made of headings, rich text and spotlights. This makes the theatre's blocks out of those as they come from
 * the delivery API, by the recipes in recipes.ts. Every one of these posts has a draft in Umbraco made of the real
 * blocks: once it is published none of its recipe's steps finds anything to do, and when all of them are, this file
 * and recipes.ts can go. RECAST=0 shows the site without any of it.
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

type Item = GridItem
type Props = Record<string, unknown>

const on = () => process.env.RECAST !== '0'
const rich = (markup: string) => ({ markup, blocks: [] })
const markupOf = (value: unknown) => (value as { markup?: string } | null | undefined)?.markup?.trim() ?? ''

export function recastContent<T extends PageContent>(page: T): T {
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

function apply(items: Item[], step: Step): Item[] | null {
  const find = (id: string, type?: string) => {
    const item = items.find((i) => i.content?.id === id)
    return item && (!type || item.content.contentType === type) ? item : undefined
  }
  const swap = (old: Item, contentType: string, properties: Props, changes: Partial<Item> = {}) =>
    items.map((i) => (i === old ? { ...i, ...changes, content: { contentType, id: old.content.id, properties } as AnyBlock } : i))

  const item = find(step.of)
  if (!item) return null
  const p = (item.content.properties ?? {}) as Props
  const type = item.content.contentType
  const spotlight = type === 'spotlightBlock' ? { title: (p.header as string) ?? '', markup: markupOf(p.text) } : null

  switch (step.make) {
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
  }
}
