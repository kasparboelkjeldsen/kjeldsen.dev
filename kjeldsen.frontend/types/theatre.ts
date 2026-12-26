/**
 * The blocks of the paper theatre.
 *
 * Written by hand, in the shape `npm run gen` will give them once their element types are in Umbraco
 * (kjeldsen.backend/code/theatre/TheatreBlocksMigration.cs). After that run, this file can be a list of
 * re-exports from `~~/server/delivery-api` like types/content.ts, or go.
 */
import type { ApiLinkModel, IApiMediaWithCropsModel } from '~~/server/delivery-api'

type Text = string | null
type Rich = { markup?: string; blocks?: unknown[] } | null
type Block<A extends string, P> = { contentType: A; id: string; properties?: Partial<P> }

/** Opens a section: a second-level heading with a figure standing on a strip of stage. */
export type ActBlock = Block<'actBlock', { title: Text; text: Text; figure: Text }>
/** One line that stands alone. `look` is `epigraph` (the default), `spoken` or `letter`. */
export type LineBlock = Block<'lineBlock', { text: Rich; who: Text; look: Text; figure: Text }>
/** An entry from a dictionary. */
export type EntryBlock = Block<'entryBlock', { word: Text; sound: Text; kind: Text; text: Rich }>
/** The short version, on the gold insert of a programme. */
export type ProgrammeBlock = Block<'programmeBlock', { title: Text; text: Rich }>
/** Who plays whom. `rows`: a line each, `Name | role`. */
export type CastBlock = Block<'castBlock', { title: Text; rows: Text; note: Text }>
/** A few numbers, large. `rows`: a line each, `93 | runs`. */
export type FiguresBlock = Block<'figuresBlock', { rows: Text; note: Text }>
/** A piece to cut out: a figure and a few words on coloured paper. `paper`: sky, rose, blush, gold or white. */
export type CutOutBlock = Block<'cutOutBlock', { title: Text; text: Rich; figure: Text; paper: Text }>
/** Said from the wings. `tone` is `note` (the default), `direction` or `warning`. */
export type AsideBlock = Block<'asideBlock', { title: Text; text: Rich; tone: Text }>
/** A ticket to somewhere else. */
export type TicketBlock = Block<'ticketBlock', { title: Text; text: Rich; link: ApiLinkModel[] | null; linkText: Text; figure: Text; award?: Text; image: IApiMediaWithCropsModel[] | null }>
/** Two things, face to face. */
export type ComparisonBlock = Block<
  'comparisonBlock',
  { leftTitle: Text; leftText: Rich; leftFigure: Text; rightTitle: Text; rightText: Rich; rightFigure: Text; note: Text }
>
/** Somebody, as a figure on a stick. `labels`: a line each. */
export type PortraitBlock = Block<'portraitBlock', { image: IApiMediaWithCropsModel[] | null; who: Text; labels: Text; text: Rich }>

/** A video from the media library, with a frame of it as its poster. `text` says what it shows. */
export type VideoBlock = Block<'videoBlock', { video: IApiMediaWithCropsModel[] | null; poster: IApiMediaWithCropsModel[] | null; title: Text; text: Text }>

export type TheatreBlock =
  | ActBlock
  | LineBlock
  | EntryBlock
  | ProgrammeBlock
  | CastBlock
  | FiguresBlock
  | CutOutBlock
  | AsideBlock
  | TicketBlock
  | ComparisonBlock
  | PortraitBlock
  | VideoBlock
  | HeroBlock
  | PostsBlock

/** The top of a page: the block in its `hero` field. See heroOf in types/content.ts. */
export type StageHeroBlock = Block<
  'stageHeroBlock',
  { title: Text; lede: Rich; links: ApiLinkModel[] | null; show: boolean | null; note: Rich; applause: Text }
>
export type WallHeroBlock = Block<'wallHeroBlock', { title: Text; lede: Rich; links: ApiLinkModel[] | null }>
export type PictureHeroBlock = Block<'pictureHeroBlock', { title: Text; lede: Rich; image: IApiMediaWithCropsModel[] | null }>
export type HeroBlock = StageHeroBlock | WallHeroBlock | PictureHeroBlock

/** The posts under a page. `from` empty: the page the block is on. `count` empty: all of them. */
export type PostsBlock = Block<
  'postsBlock',
  { title: Text; from: { route?: { path?: string | null } | null } | null; count: number | null; featured: boolean | null; linkText: Text }
>
