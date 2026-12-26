import { FIGURES, type FigureName } from '~/theatre/figures'
import { SHOW_ART, type ShowPiece } from './art'

/** One thing on the stage: a drawing, held at its own origin. Later in the list is closer to the audience. */
export type Prop = { k: string; art: string; in?: string }

const STICK =
  '<path d="M-8-14H8V220H-8Z" fill="#c9a983" stroke="#1b264f" stroke-width="2.4"/><path d="M-2 0V220M4 20V220" stroke="#9c7a55" stroke-width="1.5"/>'

const piece = (k: string, name: ShowPiece = k as ShowPiece): Prop => ({ k, art: SHOW_ART[name] })
/** One of the site's own figures, on a stick like the cast of the big stage. */
const figure = (k: string, name: FigureName, stick = true, more = ''): Prop => ({
  k,
  art: (stick ? STICK : '') + FIGURES[name].art.replaceAll('%', `show-${k}-`) + more,
})
const inside = (parent: string, ...props: Prop[]) => props.map((p) => ({ ...p, in: parent }))

export const HEADS = ['aud4', 'aud1', 'aud2', 'aud5', 'aud3', 'aud1', 'aud5', 'aud2', 'aud1', 'aud3', 'aud5', 'aud4'] as const
export const BLOCKS = ['b1', 'b2', 'b3', 'b4'] as const

const BADGE = `<g transform="translate(66 -168)">${SHOW_ART.badge}</g>`

/** The sails turn through the whole play, so they are pieces of their own: the hills need not be painted again for them. */
const SAIL = /<g data-p="turb\d">(.*?)<\/g>(<circle[^>]*\/>)/g
const sails = [...SHOW_ART.hills.matchAll(SAIL)].map((m, i): Prop => ({ k: `sail${i + 1}`, art: m[1]! + m[2]! }))
/** Where they stand, read from the drawing, so that sails and masts cannot come apart. A mast is 250 high. */
export const MILLS = [...SHOW_ART.hills.matchAll(/translate\((-?\d+) (\d+)\)(?: scale\(([\d.]+)\))?"><path[^>]*\/><g transform="translate\(0 -250\)"/g)].map((m) => {
  const scale = Number(m[3] ?? 1)
  return { x: Number(m[1]), y: Number(m[2]) - 250 * scale, scale }
})

export const FRONT: Prop[] = [
  piece('day'),
  piece('night'),
  piece('sun'),
  piece('cl1'),
  piece('cl2', 'cl1'),
  piece('cl3', 'cl1'),
  { k: 'hills', art: SHOW_ART.hills.replace(SAIL, '') },
  ...inside('hills', ...sails),
  piece('floor'),
  // Behind the edge of the Azure cloud.
  ...['tree1', 'tree2', 'tree3', 'tree4', 'tree5'].map((k) => piece(k, 'tree')),
  piece('house1'),
  piece('house2'),
  piece('window'),
  piece('gate'),
  piece('doorman-arm'),
  piece('doorman'),
  piece('bar'),
  piece('pest1'),
  piece('pest2'),
  piece('pest3'),
  piece('cabinet'),
  figure('coat', 'mannequin', true, BADGE),
  piece('hat', 'hat1'),
  piece('nuxt'),
  piece('board'),
  ...BLOCKS.map((k) => piece(k)),
  ...BLOCKS.map((_, i) => piece(`card${i + 1}`, 'card')),
  piece('stamp'),
  figure('robot', 'robot'),
  ...inside('robot', piece('r-letter', 'letter'), piece('r-page', 'page')),
  piece('letter'),
  piece('page'),
  figure('cat', 'cat'),
  piece('cat-hat', 'hat2'),
  piece('azure'),
  piece('tag'),
  piece('slate'),
  { k: 'lodge', art: '' },
  ...inside('lodge', piece('box-back'), piece('owl'), piece('glasses'), piece('box'), piece('box-front')),
  ...[1, 2, 3, 4, 5].map((i) => piece(`rose${i}`, 'rose')),
]

/** The audience, in front of the lamps. */
export const HOUSE: Prop[] = [
  ...HEADS.map((name, i) => piece(`head${i}`, name)),
  ...HEADS.map((_, i) => piece(`hat${i}`, i < HEADS.length / 2 ? 'hat1' : 'hat2')),
]

/** What a piece says on its back, in pencil. The folders are the ones in the repository. */
const note = (x: number, y: number, lines: string[], size = 30, turn = -3) =>
  `<g transform="translate(${x} ${y}) rotate(${turn})">${lines
    .map((l, i) => `<text y="${i * size * 1.05}" font-size="${size}" text-anchor="middle" fill="#4a3a2a">${l}</text>`)
    .join('')}</g>`
const taped = (y: number) =>
  `<path d="M-9-40H9V260H-9Z" fill="#c9a983" stroke="#1b264f" stroke-width="2.4"/><g transform="translate(0 ${y})">${SHOW_ART.tape}</g><g transform="translate(0 ${y + 34}) rotate(6)">${SHOW_ART.tape}</g>`
/** The same drawing from behind: its outline in bare cardboard, and what somebody wrote on it. */
const back = (k: string, art: string, notes: string, stick = ''): Prop => ({
  k,
  art: `<g filter="url(#show-card)"><g transform="scale(-1 1)">${art}</g></g>${stick}${notes}`,
})
const fig = (name: FigureName, k: string) => FIGURES[name].art.replaceAll('%', `show-${k}-`)

export const BACK: Prop[] = [
  { k: 'canvas', art: `<g transform="translate(900 0)">${SHOW_ART.canvas}</g>${note(898, 214, ['set no. 19'], 38, 2)}` },
  { k: 'b-floor', art: SHOW_ART.floor },
  // Between the figures, where there is room for them.
  { k: 'n-self', art: note(0, 0, ['note to self:', 'lazy solution'], 27, -5) },
  { k: 'n-docs', art: note(0, 0, ['knowledge/', 'has the why'], 27, 4) },
  back('b-doorman', SHOW_ART.doorman, note(4, -52, ['Cloudflare', '(free plan)'], 32)),
  back('b-coat', fig('mannequin', 'bcoat'), note(0, -176, ['kjeldsen', '.backend'], 36, -4), taped(-70)),
  back('b-nuxt', SHOW_ART.nuxt.replace(/<g transform="translate\(14 -226\).*$/, ''), note(-6, -54, ['kjeldsen', '.frontend'], 36, 3)),
  back('b-robot', fig('robot', 'brobot'), note(0, -176, ['request', '1 of 1'], 34, 4), taped(-70)),
  back('b-owl', SHOW_ART.owl, note(0, -96, ['counts', 'smiles'], 32, -4), taped(-34)),
  { k: 'b-stick', art: taped(-20) },
  back('b-azure', SHOW_ART.azure.replace(/<text.*?<\/text>/, ''), note(0, 54, ['kjeldsen.infra'], 52, 0)),
  { k: 'n-infra', art: note(0, 0, ['all of Azure is in here'], 28, 0) },
  figure('b-cat', 'cat'),
]
