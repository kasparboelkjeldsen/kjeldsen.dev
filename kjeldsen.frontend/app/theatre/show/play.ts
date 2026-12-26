import { BLOCKS, HEADS } from './cast'
import { END } from './script'
import type { Cue } from './sound'

type Gsap = typeof import('gsap').gsap
type Pose = { x?: number; y?: number; rotation?: number; scale?: number; scaleX?: number; scaleY?: number; opacity?: number }

/** Where the figures stand, in units of the 1800 x 900 stage, and where the edge of the Azure cloud is. */
const FLOOR = 752
const CLOUD = 720
/** Below the edge of the stage. */
const UNDER = 1190

/**
 * The whole play, as one paused timeline. All of it is a function of the time, so it can be paused, wound to any line,
 * photographed for the still version, and filmed.
 *
 * `spread` is 1 on a phone, where only the middle third of the stage can be seen, and grows with the room there is.
 *
 * Every prop is two elements: the outer one is where it is, the inner one how it holds itself (a walk, a bow, a hop),
 * so the two never fight over a transform. What a prop does next starts where it was left: nothing is relative.
 */
export function stagePlay(gsap: Gsap, root: HTMLElement, spread: number) {
  const cues: Cue[] = []
  const tl = gsap.timeline({ paused: true, defaults: { ease: 'power2.inOut' } })
  const el = (k: string) => root.querySelector<HTMLElement>(`[data-k="${k}"]`)!
  const body = (k: string) => el(k).firstElementChild as HTMLElement
  const part = (k: string, p: string) => el(k).querySelectorAll(`[data-p="${p}"]`)
  /** A place on the stage, counted from the middle. */
  const at = (x: number) => 900 + x * spread

  const put = (k: string, pose: Pose) => gsap.set(el(k), pose)
  const go = (t: number, k: string, d: number, pose: Pose, ease = 'power2.inOut') => tl.to(el(k), { ...pose, duration: d, ease }, t)
  const act = (t: number, k: string, d: number, pose: Pose, ease = 'power2.inOut') => tl.to(body(k), { ...pose, duration: d, ease }, t)
  const move = (t: number, targets: gsap.TweenTarget, d: number, vars: gsap.TweenVars) => tl.to(targets, { duration: d, ...vars }, t)
  const sound = (at: number, name: string) => cues.push({ at, name })

  /** Through the air, up and down again. */
  const toss = (t: number, k: string, d: number, x: number, y: number, top: number, more: Pose = {}) => {
    tl.to(el(k), { x, duration: d, ease: 'none', ...more }, t)
    tl.to(el(k), { y: top, duration: d * 0.45, ease: 'power2.out' }, t)
    tl.to(el(k), { y, duration: d * 0.55, ease: 'power2.in' }, t + d * 0.45)
  }
  /** Paper legs: it rocks from foot to foot. */
  const walk = (t: number, k: string, d: number, step = 0.24) => {
    const n = Math.max(2, Math.round(d / step))
    const s = d / n
    for (let i = 0; i < n; i++) {
      const last = i === n - 1
      act(t + i * s, k, s, { rotation: last ? 0 : i % 2 ? -4.5 : 4.5 }, 'sine.inOut')
      act(t + i * s, k, s / 2, { y: -13 }, 'sine.out')
      act(t + i * s + s / 2, k, s / 2, { y: 0 }, 'sine.in')
      sound(t + i * s + s, 'step')
    }
  }
  const hop = (t: number, k: string, height = 40, d = 0.45) => {
    act(t, k, d * 0.45, { y: -height, scaleY: 1.03 }, 'power2.out')
    act(t + d * 0.45, k, d * 0.4, { y: 0, scaleY: 0.96 }, 'power2.in')
    act(t + d * 0.85, k, d * 0.3, { scaleY: 1 }, 'power1.out')
  }
  const rise = (t: number, k: string, y: number, d = 0.7) => {
    go(t, k, d, { y }, 'back.out(1.25)')
    sound(t, 'rise')
  }
  const sink = (t: number, k: string, d = 0.5) => go(t, k, d, { y: UNDER }, 'power2.in')
  const blink = (t: number, k: string, p: string, origin: string) => {
    move(t, part(k, p), 0.07, { scaleY: 0.1, svgOrigin: origin, ease: 'none' })
    move(t + 0.1, part(k, p), 0.1, { scaleY: 1, svgOrigin: origin, ease: 'none' })
  }
  const swing = (t: number, k: string, size = 5, d = 1.8) => {
    for (const [i, a] of [size, -size * 0.6, size * 0.35, 0].entries()) act(t + (i * d) / 4, k, d / 4, { rotation: a }, 'sine.inOut')
  }

  // ---- The stage before the curtain ------------------------------------------------------------------------------
  put('day', { x: 900 })
  put('night', { x: 900, opacity: 0 })
  put('sun', { x: at(180), y: 292 })
  put('cl1', { x: 900 - 560, y: 318 })
  put('cl2', { x: 900 + 210, y: 398, scale: 0.8 })
  put('cl3', { x: 900 + 720, y: 300, scale: 1.15 })
  put('hills', { x: 0 })
  // On top of their masts.
  for (const [k, x, y, scale] of [['sail1', -420, 600, 1], ['sail2', -250, 596, 0.8], ['sail3', 1330, 570, 1], ['sail4', 2140, 560, 0.9]] as const)
    put(k, { x, y: y - 250 * scale, scale })
  put('floor', { x: 900 })
  const wx = at(-105)
  put('window', { x: wx, y: FLOOR + 12, scale: 0.88 })
  gsap.set(part('window', 'win-hand'), { scaleX: 0, svgOrigin: '104 -160' })
  gsap.set(part('window', 'win-page'), { y: -250 })
  put('robot', { x: at(222), y: UNDER, scale: 0.84 })
  const claw = { x: 113 * 0.84, y: -262 * 0.84 }
  put('r-letter', { x: 116, y: -262, scale: 0, rotation: 8 })
  put('r-page', { x: 116, y: -282, scale: 0, rotation: 6 })
  put('letter', { x: wx + 262 * 0.88, y: FLOOR + 12 - 196 * 0.88, scale: 0 })
  put('page', { x: 900, y: -300, scale: 0 })
  const far = 1560
  const gx = at(30)
  for (const [k, dx, y, s] of [['gate', 0, FLOOR + 8, 0.94], ['doorman', 0, FLOOR - 208, 0.92], ['doorman-arm', -86, FLOOR - 204, 0.92], ['bar', -178, FLOOR - 128, 1]] as const)
    put(k, { x: gx + dx + far, y, scale: s })
  gsap.set(el('doorman-arm'), { scaleX: -0.92 })
  gsap.set(body('doorman-arm'), { rotation: 118 })
  for (const k of ['pest1', 'pest2', 'pest3']) put(k, { x: -120, y: FLOOR + 6, scale: 0.92 })
  const cloudFar = 1900
  put('azure', { x: 900 + cloudFar, y: CLOUD })
  const town = [['house1', -20, 0.98], ['house2', 196, 0.98], ['tree1', 88, 0.75], ['tree2', -390, 0.95], ['tree3', 372, 1], ['tree4', 452, 0.8], ['tree5', -470, 0.72]] as const
  for (const [k, x, s] of town) put(k, { x: at(x) + cloudFar, y: CLOUD + 6, scale: s })
  put('tag', { x: at(88), y: -340 })
  const cx = at(-4)
  put('cabinet', { x: at(-212), y: UNDER, scale: 0.98 })
  put('coat', { x: cx, y: UNDER, scale: 0.94 })
  const neck = CLOUD - 268 * 0.94
  put('hat', { x: cx + 2, y: -80 })
  put('nuxt', { x: cx, y: -140, scale: 0.86 })
  const bx = at(214)
  put('board', { x: bx, y: UNDER + 110, scale: 0.92 })
  for (const k of BLOCKS) put(k, { x: cx, y: neck - 60, scale: 0 })
  for (let i = 1; i < 5; i++) put(`card${i}`, { x: at(-212), y: CLOUD - 120, scale: 0 })
  put('stamp', { x: bx + 74, y: CLOUD - 96, scale: 0, rotation: -14 })
  put('cat', { x: at(158), y: UNDER, scale: 0.86 })
  put('cat-hat', { x: at(158) - 6, y: -60, scale: 0.9 })
  put('slate', { x: at(158), y: -160 })
  put('lodge', { x: at(-140), y: -260, scale: 0.84 })
  put('owl', { y: -14 })
  put('glasses', { x: 0, y: -4, scale: 0.55 })
  const heads = HEADS.map((name, i) => ({
    x: 900 + (i - 5.5) * 138,
    y: 912 + (i % 2) * 14,
    top: { aud1: 126, aud2: 98, aud3: 142, aud4: 104, aud5: 104 }[name],
    left: i < HEADS.length / 2,
  }))
  heads.forEach((h, i) => {
    put(`head${i}`, { x: h.x, y: UNDER - 100 })
    put(`hat${i}`, { x: h.x + (HEADS[i] === 'aud2' ? 0 : 2), y: -70, scale: 0.8 })
  })
  for (let i = 1; i < 6; i++) put(`rose${i}`, { x: 900 + (i - 3) * 260, y: 1050 })
  // What is behind the set.
  const mirror = (x: number) => at(-x)
  put('canvas', { x: 0, y: 24 })
  put('b-floor', { x: 900 })
  // Their own height on the canvas: nobody stands in front of these when there is room to stand apart.
  const room = spread > 1.5 ? 1 : 0
  put('n-self', { x: mirror(300), y: 610, opacity: room })
  put('n-docs', { x: mirror(-117), y: 606, opacity: room })
  put('n-infra', { x: 1300, y: CLOUD + 78, opacity: room })
  put('b-azure', { x: 900, y: CLOUD + 28 })
  put('b-doorman', { x: mirror(-214), y: 372, scale: 1.02 })
  put('b-coat', { x: mirror(-10), y: CLOUD + 20, scale: 0.94 })
  put('b-nuxt', { x: mirror(-10), y: CLOUD + 20 - 268 * 0.94, scale: 0.92 })
  put('b-robot', { x: mirror(-222), y: CLOUD + 20, scale: 0.92 })
  put('b-owl', { x: mirror(222), y: 430, scale: 1.05 })
  put('b-stick', { x: mirror(212), y: CLOUD + 20 })
  put('b-cat', { x: mirror(212), y: UNDER, scale: 0.88 })

  // Small life in the background, all the way through.
  for (let i = 1; i < 5; i++) move(0, body(`sail${i}`), END, { rotation: 360 * (END / (7 + i)), ease: 'none' })
  for (const [i, k] of ['cl1', 'cl2', 'cl3'].entries()) move(0, body(k), 4 + i, { rotation: 1.6, repeat: Math.floor(END / (4 + i)) - 1, yoyo: true, ease: 'sine.inOut' })

  // ---- Before the curtain: the title -------------------------------------------------------------------------------
  const drapes = root.querySelectorAll('.show-drape')
  const title = root.querySelector('.show-title:not(.is-end)')
  gsap.set(title, { yPercent: -190, rotation: 0 })
  move(0.35, title, 0.9, { yPercent: 0, ease: 'back.out(1.1)' })
  sound(0.05, 'ding')
  // Three knocks, as in the old theatres.
  for (const t of [2.9, 3.25, 3.6]) {
    sound(t, 'knock')
    move(t, title, 0.05, { y: 5, ease: 'none' })
    move(t + 0.05, title, 0.18, { y: 0, ease: 'power2.out' })
  }
  move(4, title, 0.6, { yPercent: -190, ease: 'back.in(1.1)' })
  move(4.2, drapes, 1.2, { scaleX: 0, ease: 'power3.inOut' })
  sound(4.2, 'curtain')

  // ---- Act one: the question ---------------------------------------------------------------------------------------
  const look = part('window', 'win-look')
  blink(5.5, 'window', 'win-look', '0 -232')
  move(5.9, look, 0.25, { x: 8 })
  rise(5.8, 'robot', FLOOR, 0.75)
  move(6.9, part('window', 'win-hand'), 0.4, { scaleX: 1, svgOrigin: '104 -160', ease: 'back.out(1.6)' })
  go(7.1, 'letter', 0.35, { scale: 0.84 }, 'back.out(2)')
  sound(7.1, 'pop')
  toss(7.9, 'letter', 0.6, at(222) + claw.x + 3, FLOOR + claw.y, FLOOR - 400, { rotation: 368 })
  tl.set(el('letter'), { scale: 0 }, 8.5)
  tl.set(el('r-letter'), { scale: 1 }, 8.5)
  sound(8.5, 'tick')
  move(8.5, part('window', 'win-hand'), 0.3, { scaleX: 0, svgOrigin: '104 -160', ease: 'power2.in' })
  hop(8.5, 'robot', 34)
  act(9, 'robot', 0.25, { rotation: 8 })
  act(9.3, 'robot', 0.25, { rotation: 0 })

  // The set rolls by behind it; the walk stays in the middle, where a phone can see it.
  const travel = (t: number, d: number, shift: number, props: string[], hills: number) => {
    for (const k of props) go(t, k, d, { x: (gsap.getProperty(el(k), 'x') as number) + shift }, 'sine.inOut')
    go(t, 'hills', d, { x: hills }, 'sine.inOut')
  }
  const gate = ['gate', 'doorman', 'doorman-arm', 'bar']
  travel(9.6, 3, -far, ['window'], -420)
  for (const [k, x] of [['gate', gx], ['doorman', gx], ['doorman-arm', gx - 86], ['bar', gx - 178]] as const) go(9.6, k, 3, { x }, 'sine.inOut')
  const rx = at(-224)
  go(9.6, 'robot', 3, { x: rx }, 'sine.inOut')
  walk(9.6, 'robot', 3)

  // ---- Act two: the door -------------------------------------------------------------------------------------------
  const eyes = part('doorman', 'door-eyes')
  move(10.5, body('doorman'), 1.1, { y: -9, repeat: 7, yoyo: true, ease: 'sine.inOut' })
  move(10.5, body('doorman-arm'), 1.1, { y: -9, repeat: 7, yoyo: true, ease: 'sine.inOut' })
  move(12.7, eyes, 0.2, { x: -9 })
  blink(13.4, 'doorman', 'door-eyes', '0 -52')
  const bonk = (t: number, k: string, x: number) => {
    move(t - 0.16, body('doorman-arm'), 0.14, { rotation: 150, ease: 'power1.out' })
    move(t - 0.02, body('doorman-arm'), 0.12, { rotation: 20, ease: 'power3.in' })
    move(t + 0.3, body('doorman-arm'), 0.3, { rotation: 118 })
    toss(t + 0.06, k, 0.95, x, 1000, 150, { rotation: -900 })
    sound(t + 0.06, 'bonk')
  }
  const scurry = (t: number, k: string, d: number, x: number) => {
    go(t, k, d, { x }, 'none')
    move(t, body(k), 0.09, { y: -9, rotation: 5, repeat: Math.round(d / 0.09) | 1, yoyo: true, ease: 'sine.inOut' })
    sound(t, 'scurry')
  }
  scurry(13.9, 'pest1', 0.95, gx - 236)
  bonk(14.9, 'pest1', -100)
  scurry(14.75, 'pest2', 0.95, gx - 236)
  bonk(15.75, 'pest2', 60)
  // The third one has seen what happened to the other two.
  scurry(15.5, 'pest3', 1, at(-320))
  act(16.65, 'pest3', 0.12, { scaleY: 1.18, y: -10 }, 'power2.out')
  act(16.95, 'pest3', 0.12, { scaleY: 1, y: 0 })
  tl.set(el('pest3'), { scaleX: -0.92 }, 17.05)
  scurry(17.1, 'pest3', 0.7, -160)
  hop(16.6, 'robot', 16, 0.3)
  // A salute, and up it goes.
  move(17, body('doorman-arm'), 0.25, { rotation: 52, ease: 'back.out(2)' })
  move(17.6, body('doorman-arm'), 0.25, { rotation: 118 })
  move(17.3, part('bar', 'bar-arm'), 0.6, { rotation: -82, svgOrigin: '0 0', ease: 'back.out(1.3)' })
  sound(17.3, 'creak')

  // ---- Act three: the cloud ----------------------------------------------------------------------------------------
  for (const [k, x] of [['gate', gx], ['doorman', gx], ['doorman-arm', gx - 86], ['bar', gx - 178]] as const) go(17.9, k, 3.1, { x: x - 1900 }, 'sine.inOut')
  go(17.9, 'hills', 3.1, { x: -900 }, 'sine.inOut')
  go(17.9, 'azure', 3.1, { x: 900 }, 'sine.inOut')
  for (const [k, x] of town) go(17.9, k, 3.1, { x: at(x) }, 'sine.inOut')
  walk(17.9, 'robot', 1.6)
  // One hop, and the cloud is under it.
  go(19.5, 'robot', 0.28, { y: CLOUD - 110 }, 'power2.out')
  go(19.78, 'robot', 0.3, { y: CLOUD }, 'power2.in')
  sound(19.5, 'boing')
  walk(20.1, 'robot', 0.9, 0.3)
  // The cloud gives a little when somebody lands on it.
  const onCloud = ['azure', ...town.map(([k]) => k), 'robot']
  for (const k of onCloud) {
    act(20.05, k, 0.25, { y: 9 }, 'sine.out')
    act(20.3, k, 0.7, { y: 0 }, 'sine.inOut')
  }
  hop(21.4, 'house1', 14, 0.35)
  hop(21.6, 'house2', 14, 0.35)
  sound(21.4, 'tick')
  sound(21.6, 'tick')
  go(22.4, 'tag', 0.7, { y: 366 }, 'bounce.out')
  swing(22.5, 'tag', 9, 2)
  sound(22.7, 'tag')
  act(23.1, 'robot', 0.3, { rotation: 7 })
  act(24, 'robot', 0.3, { rotation: 0 })

  // ---- Act four: hovedløst -----------------------------------------------------------------------------------------
  go(24.5, 'tag', 0.5, { y: -340 }, 'power2.in')
  for (const [i, [k]] of town.entries()) sink(24.55 + i * 0.05, k, 0.55)
  sink(24.7, 'robot', 0.45)
  rise(25.3, 'cabinet', CLOUD + 6)
  rise(25.55, 'coat', CLOUD)
  tl.set(el('robot'), { x: bx }, 25.4)
  rise(26, 'robot', CLOUD)
  // It has a hat for it. There is nothing to put the hat on.
  act(27, 'robot', 0.3, { rotation: -7 })
  go(27.2, 'hat', 0.75, { y: neck - 118 }, 'power2.in')
  go(27.95, 'hat', 0.35, { y: neck - 118 }, 'none')
  act(27.95, 'hat', 0.15, { rotation: 9 })
  go(28.3, 'hat', 0.22, { y: neck + 6 }, 'power3.in')
  act(28.3, 'hat', 0.22, { rotation: -5 })
  sound(28.5, 'thud')
  act(28.5, 'coat', 0.1, { scaleY: 0.96 }, 'power2.out')
  act(28.6, 'coat', 0.4, { scaleY: 1 }, 'elastic.out(1,0.5)')
  act(28.8, 'robot', 0.25, { rotation: 6 })
  act(29.2, 'robot', 0.25, { rotation: 0 })
  go(29.45, 'hat', 0.5, { y: -120 }, 'power2.in')

  // The head arrives on strings.
  go(29.9, 'nuxt', 1.3, { y: neck + 10 }, 'bounce.out')
  sound(30.3, 'thud')
  act(30.35, 'coat', 0.1, { scaleY: 0.95 }, 'power2.out')
  act(30.45, 'coat', 0.5, { scaleY: 1 }, 'elastic.out(1,0.45)')
  const lids = part('nuxt', 'nuxt-lids')
  const wink = (t: number) => {
    tl.set(lids, { opacity: 1 }, t)
    tl.set(lids, { opacity: 0 }, t + 0.14)
  }
  wink(31.5)
  wink(31.8)
  /** The coat and its head are one now, and bow and hop as one. */
  const both = (t: number, d: number, pose: Pose, ease?: string) => {
    act(t, 'coat', d, pose, ease)
    move(t, body('nuxt'), d, { ...pose, transformOrigin: `0px ${268 * (0.94 / 0.86)}px`, ease: ease ?? 'power2.inOut' })
  }
  both(32, 0.22, { y: -26 }, 'power2.out')
  both(32.22, 0.22, { y: 0 }, 'power2.in')
  hop(32.3, 'robot', 40)
  sound(32, 'boing')
  sink(32.9, 'robot', 0.45)
  rise(33.25, 'board', CLOUD + 6)

  // Words go in on the left. A page comes out on the right.
  const slots = [[0, -303], [0, -224], [-41, -138], [69, -138]] as const
  const mouth = { x: cx, y: neck - 34 }
  BLOCKS.forEach((k, i) => {
    const t = 34.1 + i * 0.95
    const card = `card${i + 1}`
    const from = [[-46, -160], [44, -110], [-46, -60], [44, -160]][i]!
    put(card, { x: at(-212) + from[0]!, y: CLOUD + from[1]! })
    act(t - 0.05, 'cabinet', 0.12, { rotation: i % 2 ? 1.6 : -1.6 })
    act(t + 0.07, 'cabinet', 0.2, { rotation: 0 })
    go(t, card, 0.18, { scale: 1.15 }, 'back.out(2)')
    sound(t, 'tick')
    toss(t + 0.12, card, 0.55, mouth.x, mouth.y, neck - 210, { rotation: 360, scale: 0.7 })
    tl.set(el(card), { scale: 0 }, t + 0.67)
    move(t + 0.62, body('nuxt'), 0.1, { scaleX: 1.08, scaleY: 0.9, transformOrigin: '0 0', ease: 'power2.out' })
    move(t + 0.74, body('nuxt'), 0.3, { scaleX: 1, scaleY: 1, transformOrigin: '0 0', ease: 'back.out(3)' })
    sound(t + 0.62, 'gulp')
    wink(t + 0.66)
    const slot = slots[i]!
    tl.set(el(k), { x: mouth.x, y: mouth.y, scale: 0.25, rotation: -200 }, t + 0.8)
    toss(t + 0.8, k, 0.6, bx + slot[0] * 0.92, CLOUD + 6 + slot[1] * 0.92, neck - 250, { rotation: 0, scale: 0.92 })
    act(t + 1.4, 'board', 0.08, { rotation: 1.5 })
    act(t + 1.48, 'board', 0.3, { rotation: 0 }, 'elastic.out(1,0.4)')
    sound(t + 1.4, `block${i + 1}`)
  })
  tl.set(el('stamp'), { scale: 2.6, opacity: 0 }, 38.5)
  go(38.55, 'stamp', 0.16, { scale: 1.1, opacity: 1 }, 'power3.in')
  sound(38.7, 'stamp')
  const page = ['board', ...BLOCKS, 'stamp']
  for (const k of page) {
    act(38.7, k, 0.06, { y: 7 }, 'none')
    act(38.76, k, 0.3, { y: 0 }, 'elastic.out(1,0.4)')
  }

  // ---- Act five: the house -----------------------------------------------------------------------------------------
  for (const k of page) act(39.5, k, 0.6, { y: 760 }, 'power2.in')
  sink(39.55, 'cabinet')
  sink(39.65, 'coat')
  go(39.4, 'nuxt', 0.6, { y: -140 }, 'power2.in')
  go(39.4, 'night', 1.8, { opacity: 1 }, 'sine.inOut')
  go(39.4, 'sun', 1.8, { y: 780 }, 'sine.in')
  go(39.9, 'lodge', 1.1, { y: 540 }, 'back.out(1.1)')
  swing(40.8, 'lodge', 1.6, 2)
  sound(40, 'rise')
  heads.forEach((h, i) => go(40.3 + Math.abs(i - 5.5) * 0.06, `head${i}`, 0.7, { y: h.y }, 'back.out(1.3)'))
  // Opera glasses up, and a good look round.
  go(41.5, 'glasses', 0.5, { y: -138, scale: 1 }, 'back.out(1.4)')
  const watch = (t: number, d: number, a: number) => {
    for (const k of ['owl', 'glasses']) act(t, k, d, { rotation: a, x: a * 1.6 })
  }
  watch(42.1, 0.5, -9)
  watch(42.9, 0.6, 9)
  go(42.2, 'slate', 0.8, { y: 214 }, 'back.out(1.2)')
  swing(42.9, 'slate', 2.5, 1.6)
  gsap.set(part('slate', 'tally-a'), { opacity: 0 })
  gsap.set(part('slate', 'tally-b'), { opacity: 0 })
  rise(43, 'cat', CLOUD + 8)

  const crown = (i: number, t: number) => {
    const h = heads[i]!
    const land = h.y - h.top + (h.left ? 14 : 20)
    go(t, `hat${i}`, 0.5, { y: land }, 'power2.in')
    for (const k of [`head${i}`, `hat${i}`]) {
      act(t + 0.5, k, 0.08, { y: 9 }, 'power2.out')
      act(t + 0.58, k, 0.4, { y: 0 }, 'elastic.out(1,0.5)')
    }
    if (i % 2) sound(t + 0.5, 'tick')
  }
  heads.forEach((h, i) => crown(i, (h.left ? 43.7 : 46.9) + (h.left ? i : i - 6) * 0.11))
  watch(44.4, 0.4, -10)
  tl.set(part('slate', 'tally-a'), { opacity: 1 }, 45.4)
  sound(45.4, 'chalk')
  watch(47.6, 0.4, 10)
  // The right side of the house likes its hats.
  heads.forEach((h, i) => {
    if (h.left) return
    for (const k of [`head${i}`, `hat${i}`]) move(48.4 + (i % 3) * 0.1, body(k), 0.2, { y: -20, repeat: 9, yoyo: true, ease: 'sine.inOut' })
  })
  tl.set(part('slate', 'tally-b'), { opacity: 1 }, 48.9)
  sound(48.9, 'chalk')
  // The cat gets one too.
  const crownCat = CLOUD + 8 - 296 * 0.86
  go(49.4, 'cat-hat', 0.6, { y: crownCat }, 'power2.in')
  sound(50, 'tick')
  watch(50.2, 0.4, 14)
  act(51, 'cat', 0.5, { rotation: 7 })
  act(51, 'cat-hat', 0.5, { x: 34, y: 6, rotation: 9 })
  toss(51.6, 'cat-hat', 0.75, at(158) + 190, 1080, crownCat - 34, { rotation: 140 })
  sound(51.6, 'whistle')
  act(52, 'cat', 0.4, { rotation: 0 })

  // ---- All the way back --------------------------------------------------------------------------------------------
  heads.forEach((h, i) => {
    const t = 52.9 + Math.abs(i - 5.5) * 0.04
    go(t, `head${i}`, 0.5, { y: h.y + 320 }, 'power2.in')
    go(t, `hat${i}`, 0.5, { y: h.y + 320 - h.top }, 'power2.in')
  })
  sink(53, 'cat')
  go(52.9, 'slate', 0.5, { y: -160 }, 'power2.in')
  go(53, 'lodge', 0.6, { y: -300 }, 'power2.in')
  tl.set(el('robot'), { x: at(120), scaleX: -0.84 }, 53)
  tl.set(el('r-letter'), { scale: 0 }, 53)
  tl.set(el('r-page'), { scale: 1, scaleX: -1 }, 53)
  rise(53.35, 'robot', CLOUD, 0.6)
  go(53.9, 'azure', 2.2, { x: 900 + cloudFar }, 'power1.in')
  go(53.9, 'hills', 3, { x: 0 }, 'sine.inOut')
  walk(53.9, 'robot', 3, 0.2)
  go(54.9, 'robot', 0.4, { y: FLOOR }, 'power1.in')
  for (const [k, x] of [['gate', gx], ['doorman', gx], ['doorman-arm', gx - 86], ['bar', gx - 178]] as const) go(54.3, k, 2.2, { x: x + 1800 }, 'none')
  move(54.9, body('doorman-arm'), 0.2, { rotation: 52, ease: 'back.out(2)' })
  go(54.7, 'window', 2.3, { x: wx }, 'power2.out')
  go(53.9, 'robot', 3, { x: at(236) }, 'sine.inOut')
  const lands = { x: wx, y: FLOOR + 12 - 268 * 0.88 }
  tl.set(el('page'), { x: at(236) - claw.x, y: FLOOR - 282 * 0.84, scale: 0.84, rotation: -6 }, 57.1)
  tl.set(el('r-page'), { scale: 0, scaleX: 0 }, 57.1)
  toss(57.1, 'page', 0.6, lands.x, lands.y, 250, { rotation: -360, scale: 1.5 })
  tl.set(el('page'), { scale: 0 }, 57.7)
  tl.set(part('window', 'win-page'), { y: 0 }, 57.7)
  act(57.7, 'window', 0.08, { scaleY: 0.985 }, 'power2.out')
  act(57.78, 'window', 0.5, { scaleY: 1 }, 'elastic.out(1,0.4)')
  sound(57.7, 'tada')
  hop(58, 'robot', 46)
  hop(58.6, 'robot', 46)

  // ---- Curtain call ------------------------------------------------------------------------------------------------
  go(60.3, 'window', 0.9, { x: wx - far }, 'power2.in')
  go(60.3, 'robot', 0.7, { x: at(-222) }, 'power2.inOut')
  walk(60.3, 'robot', 0.7, 0.2)
  tl.set(el('robot'), { scaleX: 0.84 }, 60.95)
  tl.set(el('coat'), { x: at(-10) }, 60)
  rise(61, 'coat', FLOOR)
  const collar = FLOOR - 268 * 0.94
  go(61.1, 'nuxt', 0.9, { x: at(-10), y: collar + 10 }, 'bounce.out')
  rise(61.2, 'cat', FLOOR + 6)
  tl.set(el('cat'), { x: at(212) }, 60)
  tl.set(el('doorman'), { x: at(-214), y: -240 }, 60)
  tl.set(el('doorman-arm'), { x: at(-214) - 86, y: -236 }, 60)
  go(61.2, 'doorman', 0.9, { y: 356 }, 'back.out(1.1)')
  go(61.2, 'doorman-arm', 0.9, { y: 360 }, 'back.out(1.1)')
  tl.set(el('lodge'), { x: at(222), scale: 0.7 }, 60)
  go(61.2, 'lodge', 0.9, { y: 396 }, 'back.out(1.1)')
  tl.set([body('glasses'), body('owl')], { rotation: 0, x: 0 }, 60)
  tl.set(el('glasses'), { y: -4, scale: 0.55 }, 60)
  // Everybody bows. Almost.
  sound(62.2, 'applause')
  for (const [t, a] of [[62.4, 13], [63.7, 11]] as const) {
    act(t, 'robot', 0.4, { rotation: a })
    act(t + 0.55, 'robot', 0.4, { rotation: 0 })
    both(t + 0.08, 0.4, { rotation: a * 0.75 })
    both(t + 0.63, 0.4, { rotation: 0 })
    act(t + 0.1, 'doorman', 0.4, { rotation: a })
    act(t + 0.65, 'doorman', 0.4, { rotation: 0 })
    act(t + 0.14, 'owl', 0.4, { y: 26 })
    act(t + 0.7, 'owl', 0.4, { y: 0 })
  }
  const roses = [[-300, 846], [-120, 868], [212, 0], [70, 850], [330, 862]] as const
  roses.forEach(([x, y], i) => {
    const t = 62.6 + i * 0.32
    if (y) toss(t, `rose${i + 1}`, 0.9, at(x), y, 420, { rotation: 450 + i * 9 })
    else {
      // One hits the cat, who has seen worse.
      toss(t, `rose${i + 1}`, 0.75, at(x), FLOOR - 270, 330, { rotation: 380 })
      toss(t + 0.75, `rose${i + 1}`, 0.6, at(x) - 96, 856, FLOOR - 340, { rotation: 640 })
      blinkCat(t + 0.75)
      sound(t + 0.75, 'tick')
    }
  })
  function blinkCat(t: number) {
    act(t, 'cat', 0.07, { scaleY: 0.97 }, 'none')
    act(t + 0.07, 'cat', 0.3, { scaleY: 1 }, 'power1.out')
  }

  // The whole set turns round.
  const turn = root.querySelector('.show-turn')
  move(65.3, turn, 2.1, { rotationY: 180, ease: 'power2.inOut' })
  move(65.3, turn, 1.05, { z: -520, ease: 'sine.out' })
  move(66.35, turn, 1.05, { z: 0, ease: 'sine.in' })
  sound(65.3, 'creak')
  sound(66.4, 'creak')
  for (const [i, k] of ['b-nuxt', 'b-doorman', 'b-owl'].entries()) swing(67.2 + i * 0.12, k, 2.2, 2.4)
  // One of them is not made of cardboard.
  go(70.6, 'b-cat', 0.9, { y: CLOUD + 126 }, 'back.out(1.2)')
  sound(70.6, 'rise')
  act(72.6, 'b-cat', 0.5, { rotation: 5 })
  act(73.6, 'b-cat', 0.5, { rotation: 0 })

  move(75.2, drapes, 1.3, { scaleX: 1, ease: 'power3.inOut' })
  sound(75.2, 'curtain')
  const end = root.querySelector('.show-title.is-end')
  gsap.set(end, { yPercent: -200 })
  move(76.5, end, 0.9, { yPercent: 0, ease: 'back.out(1.1)' })
  sound(76.6, 'ding')
  tl.set({}, {}, END)
  return { tl, cues }
}
