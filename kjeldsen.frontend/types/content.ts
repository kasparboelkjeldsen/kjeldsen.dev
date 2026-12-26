/**
 * Content types.
 *
 * These are **generated**, not hand-written. Umbraco emits a schema per document, element and
 * media type into the delivery OpenAPI document when
 * `Umbraco:CMS:DeliveryApi:OpenApi:GenerateContentTypeSchemas` is on, so `npm run gen` produces a
 * real discriminated union on `contentType` with typed `properties`.
 *
 * This file only re-exports the generated names under shorter local aliases and holds the couple of
 * helpers that do not come out of the generator. If a doctype changes, run `npm run gen` — nothing
 * here needs editing.
 */
import type { ApiBlockGridModel, IApiContentResponseModel, IApiElementModel } from '~~/server/delivery-api'
import type { GeneratedGraphic } from '~~/shared/graphics'
import type { HeroBlock, TheatreBlock } from './theatre'

/** Any page response. A union discriminated on `contentType`. */
export type PageContent = IApiContentResponseModel

/** Any block. Also a union discriminated on `contentType`. */
export type AnyBlock = IApiElementModel | TheatreBlock

export type BlockGrid = Omit<ApiBlockGridModel, 'items'> & { items: GridItem[] }
export type GridItem = Omit<ApiBlockGridModel['items'][number], 'content' | 'areas'> & {
  content: AnyBlock
  areas: { alias: string; rowSpan: number; columnSpan: number; items: GridItem[] }[]
}

/**
 * Fields that reach a payload after the OpenAPI schemas were written, so the generated models do
 * not know them. Declared once here; whoever writes or reads one casts `properties` to it.
 */

/** On every page's `properties`: what it depends on (Kraftvaerk.Umbraco.Headless.CacheKeys, in the CMS). */
export type WithCacheKeys = { cacheKeys?: string[] | null }

/** On a code block's `properties`: one HTML string per line, and the fence's language (server/utils/highlight.ts). */
export type CodeBlockExtras = { highlighted?: string[]; language?: string }

/** On a Data Visio block's `properties`: the chart as a server-drawn SVG (server/utils/visio.ts). */
export type VisioExtras = { still?: string | null }

/** One picture on a Photo Wall, and what is written under it. */
export interface WallPhoto {
  url: string
  width: number | null
  height: number | null
  focal: { left: number; top: number } | null
  name: string
  note: string
}

/** On a Photo Wall block's `properties`: what is in its folder (server/utils/photo-wall.ts). */
export type PhotoWallExtras = { photos?: WallPhoto[] }

/** One listing card's picture. Width and height are the source media's, for aspect ratio. */
export interface ChildImage {
  url: string
  width: number | null
  height: number | null
}

/** The subset of a child document a listing actually needs (server/utils/children.ts builds it). */
export interface ChildSummary {
  id: string
  name: string | null
  contentType: string | null
  path: string | null
  updateDate: string
  /**
   * Card fields, from the `seoComposition` the child's type is composed with. Null on children that
   * carry no such composition - writers, for one - so a listing can fall back to `name`.
   */
  title: string | null
  description: string | null
  date: string | null
  authors: string[]
  image: ChildImage | null
  /** The list image when it is a Generated Graphics item instead of a photo; `image` is null then. */
  graphic: GeneratedGraphic | null
  /** The paper figure on the post's playbill, by name (app/theatre/figures.ts); its list picture when there is none. */
  poster?: string | null
}

/** The block in a page's `hero` field: what its top is made of. Null when an editor left it empty. */
export function heroOf(content: PageContent | null | undefined): HeroBlock | null {
  const hero = (content?.properties as { hero?: { items?: { content?: AnyBlock | null }[] } | null } | undefined)?.hero
  return (hero?.items?.[0]?.content as HeroBlock | undefined) ?? null
}

/**
 * Reads the grid off any page that has one.
 *
 * Not every content type declares `grid`, so this avoids making every caller narrow the union
 * first just to ask a question that has a sensible answer for all of them.
 */
export function gridOf(content: PageContent | null | undefined): BlockGrid | null {
  const grid = (content?.properties as { grid?: BlockGrid | null } | undefined)?.grid
  return grid ?? null
}
