/**
 * The orchestra: a music box and a box of wooden noises, made on the spot with Web Audio. No files.
 *
 * Everything that sounds has a time on the same clock as the play, and is booked a moment ahead of it. So a pause is
 * a pause, and a jump to another line starts the music in the right bar.
 */
export type Cue = { at: number; name: string }
type Event = { at: number; play: (ctx: BaseAudioContext, out: AudioNode, t: number) => void }

const hz = (note: number) => 440 * 2 ** ((note - 69) / 12)

function tone(ctx: BaseAudioContext, out: AudioNode, t: number, f: number, o: { to?: number; d: number; v: number; type?: OscillatorType; a?: number }) {
  const osc = ctx.createOscillator()
  const gain = ctx.createGain()
  osc.type = o.type ?? 'sine'
  osc.frequency.setValueAtTime(f, t)
  if (o.to) osc.frequency.exponentialRampToValueAtTime(o.to, t + o.d)
  gain.gain.setValueAtTime(0.0001, t)
  gain.gain.exponentialRampToValueAtTime(o.v, t + (o.a ?? 0.004))
  gain.gain.exponentialRampToValueAtTime(0.0001, t + o.d)
  osc.connect(gain).connect(out)
  osc.start(t)
  osc.stop(t + o.d + 0.02)
}

const noises = new WeakMap<BaseAudioContext, AudioBuffer>()
function hiss(ctx: BaseAudioContext, out: AudioNode, t: number, o: { f: number; to?: number; q?: number; d: number; v: number; a?: number; type?: BiquadFilterType }) {
  let buffer = noises.get(ctx)
  if (!buffer) {
    buffer = ctx.createBuffer(1, ctx.sampleRate * 2, ctx.sampleRate)
    const data = buffer.getChannelData(0)
    for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1
    noises.set(ctx, buffer)
  }
  const source = ctx.createBufferSource()
  const filter = ctx.createBiquadFilter()
  const gain = ctx.createGain()
  source.buffer = buffer
  source.loop = true
  filter.type = o.type ?? 'bandpass'
  filter.Q.value = o.q ?? 1
  filter.frequency.setValueAtTime(o.f, t)
  if (o.to) filter.frequency.exponentialRampToValueAtTime(o.to, t + o.d)
  gain.gain.setValueAtTime(0.0001, t)
  gain.gain.exponentialRampToValueAtTime(o.v, t + (o.a ?? 0.003))
  gain.gain.exponentialRampToValueAtTime(0.0001, t + o.d)
  source.connect(filter).connect(gain).connect(out)
  source.start(t, (t * 0.37) % 1.5)
  source.stop(t + o.d + 0.02)
}

/** One tooth of the music box. */
const pluck = (note: number, v: number, d = 1.3): Event['play'] => (ctx, out, t) => {
  tone(ctx, out, t, hz(note), { d, v })
  tone(ctx, out, t, hz(note) * 3.01, { d: d * 0.35, v: v * 0.22 })
  tone(ctx, out, t, hz(note) * 5.4, { d: 0.06, v: v * 0.16 })
}
const wood = (f: number, v: number, d = 0.07): Event['play'] => (ctx, out, t) => {
  tone(ctx, out, t, f, { to: f * 0.72, d, v, type: 'triangle' })
  hiss(ctx, out, t, { f: f * 2.4, q: 2, d: d * 0.5, v: v * 0.6 })
}
const all = (...plays: Event['play'][]): Event['play'] => (ctx, out, t) => plays.forEach((p) => p(ctx, out, t))
const later = (dt: number, play: Event['play']): Event['play'] => (ctx, out, t) => play(ctx, out, t + dt)
const row = (n: number, gap: number, make: (i: number) => Event['play']) => all(...Array.from({ length: n }, (_, i) => later(i * gap, make(i))))
const slide = (f: number, to: number, d: number, v: number, type: OscillatorType = 'sine'): Event['play'] => (ctx, out, t) => tone(ctx, out, t, f, { to, d, v, type, a: 0.02 })
const rush = (f: number, to: number, d: number, v: number): Event['play'] => (ctx, out, t) => hiss(ctx, out, t, { f, to, d, v, a: d * 0.35, q: 0.8 })

const NOISES: Record<string, Event['play']> = {
  ding: (ctx, out, t) => [[2093, 0.3, 2.2], [4190, 0.12, 1.4], [5660, 0.07, 0.8]].forEach(([f, v, d]) => tone(ctx, out, t, f!, { v: v!, d: d! })),
  knock: all(wood(210, 0.75, 0.13), wood(120, 0.6, 0.16)),
  curtain: rush(500, 1500, 1.2, 0.16),
  rise: all(wood(420, 0.16), later(0.09, wood(560, 0.16))),
  step: wood(330, 0.1, 0.05),
  tick: wood(980, 0.2, 0.06),
  pop: slide(420, 900, 0.09, 0.22),
  bonk: all(wood(300, 0.6, 0.12), slide(700, 240, 0.35, 0.18)),
  scurry: row(8, 0.1, (i) => wood(1300 + (i % 2) * 260, 0.09, 0.03)),
  creak: row(16, 0.085, (i) => wood(620 + (i % 3) * 60, 0.11, 0.04)),
  boing: slide(220, 560, 0.28, 0.24, 'triangle'),
  tag: row(3, 0.13, (i) => wood(760 - i * 120, 0.2 - i * 0.05)),
  thud: all(wood(150, 0.6, 0.16), slide(110, 55, 0.2, 0.4)),
  gulp: slide(420, 170, 0.12, 0.26, 'triangle'),
  block1: all(wood(420, 0.25), pluck(86, 0.2)),
  block2: all(wood(420, 0.25), pluck(88, 0.2)),
  block3: all(wood(420, 0.25), pluck(90, 0.2)),
  block4: all(wood(420, 0.25), pluck(93, 0.2)),
  stamp: all(wood(130, 0.85, 0.16), rush(900, 300, 0.12, 0.3)),
  chalk: row(5, 0.07, () => (ctx, out, t) => hiss(ctx, out, t, { f: 5200, q: 4, d: 0.05, v: 0.12 })),
  whistle: slide(1500, 380, 0.7, 0.09),
  tada: row(4, 0.07, (i) => pluck([86, 90, 93, 98][i]!, 0.24, 1.8)),
  // Paper hands, a small house. Not one of them may be clapped at zero: Web Audio throws.
  applause: row(74, 0.042, (i) => (ctx, out, t) => hiss(ctx, out, t + ((i * 7919) % 31) / 900, { f: 900 + ((i * 6131) % 1300), q: 1.4, d: 0.045, v: 0.17 * Math.min(1, (i + 1) / 8) * Math.min(1, (74 - i) / 22) })),
}

// ---- The tune: a waltz in D, a bar to a string, a beat to a note; "-" holds ------------------------------------------
const BEAT = 0.42
const START = 5.4
const CHORDS: Record<string, [bass: number, a: number, b: number]> = {
  D: [50, 66, 69], G: [43, 67, 71], A: [45, 64, 67], Em: [52, 67, 71], Bm: [47, 66, 74], 'F#m': [54, 69, 73], Gm: [43, 67, 70],
}
const A1 = 'D 78 81 -|D 86 - 81|G 83 79 83|D 81 - -|G 79 83 -|Em 76 79 -|D 78 76 74|A 76 - -'
const A2 = 'D 78 81 -|D 86 - 81|G 83 79 83|D 81 - 78|G 79 78 76|A 73 76 79|D 74 - 78|D 74 - -'
const B = 'Bm 83 - 86|F#m 85 - 81|G 83 81 79|D 78 - -|G 79 78 79|D 81 - 78|Em 76 79 83|A 81 - -'
const NIGHT = 'Bm 71 - 74|F#m 73 - -|G 71 - 67|D 69 - -|Gm 70 - 74|D 69 - 66|Em 67 - 71|A 69 - -|Bm 71 - 74|A 73 - 76'
const CODA = 'G 79 83 -|A 81 85 -|D 86 - 90|D 98 - -'
const SONG = [A1, A2, B, A1.split('|').slice(0, 4).join('|'), NIGHT, A1.split('|').slice(0, 6).join('|'), A2, CODA].join('|').split('|')

const tune: Event[] = SONG.flatMap((bar, i) => {
  const [chord, ...notes] = bar.split(' ')
  const at = START + i * 3 * BEAT
  const [bass, a, b] = CHORDS[chord!]!
  // Softer in the evening, fuller for the curtain call.
  const night = i >= 28 && i < 38
  const v = night ? 0.13 : i >= 44 ? 0.2 : 0.17
  return [
    { at, play: pluck(bass, v * 0.8, 0.9) },
    ...(night ? [] : [1, 2].map((n) => ({ at: at + n * BEAT, play: all(pluck(a, v * 0.3, 0.5), pluck(b, v * 0.3, 0.5)) }))),
    ...notes.flatMap((n, k) => (n === '-' ? [] : [{ at: at + k * BEAT, play: pluck(Number(n), v, night ? 2 : 1.3) }])),
    ...(i >= 44 && i < 52 ? [{ at: at + BEAT * 1.5, play: pluck(a + 12, v * 0.3, 0.6) }] : []),
  ]
})

/** Everything that sounds, in order. */
export function score(cues: Cue[]): Event[] {
  return [...tune, ...cues.map((c) => ({ at: c.at, play: NOISES[c.name] ?? (() => {}) }))].sort((x, y) => x.at - y.at)
}
/** The end of the chain: not too loud, and no two things together louder than that. */
export function orchestra(ctx: BaseAudioContext) {
  const out = ctx.createGain()
  const press = ctx.createDynamicsCompressor()
  out.connect(press).connect(ctx.destination)
  return out
}

const AHEAD = 0.18

export function createSound(cues: Cue[]) {
  const events = score(cues)
  const ctx = new AudioContext()
  const out = orchestra(ctx)
  out.gain.value = 0
  let next = 0
  let last = -1

  return {
    /** Told the time of the play on every frame. */
    follow(t: number, playing: boolean) {
      if (t < last || t > last + 0.4) next = events.findIndex((e) => e.at >= t)
      last = t
      if (next < 0) return
      for (; next < events.length && events[next]!.at < t + AHEAD; next++) {
        const e = events[next]!
        if (playing && out.gain.value > 0) e.play(ctx, out, ctx.currentTime + Math.max(0, e.at - t))
      }
    },
    loud(on: boolean) {
      void ctx.resume()
      out.gain.setTargetAtTime(on ? 0.8 : 0, ctx.currentTime, 0.03)
    },
    close: () => void ctx.close(),
  }
}
export type Sound = ReturnType<typeof createSound>
