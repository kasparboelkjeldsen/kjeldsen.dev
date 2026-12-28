<template>
  <!-- A native modal dialog: the top layer, a focus trap, Escape and the way back to the bell come with it. -->
  <dialog ref="dialog" class="show on-house" :class="{ 'is-over': over }" aria-label="How a page gets to you, a paper play" @close="emit('close')" @cancel="stop" @keydown="key">
    <div ref="house" class="show-house stage" @click="toggle">
      <div class="show-world" :style="{ transform: `translateX(-50%) scale(${scale})` }" aria-hidden="true">
        <svg class="show-defs" width="0" height="0">
          <pattern id="show-ht" width="7" height="7" patternUnits="userSpaceOnUse" patternTransform="rotate(38)"><path d="M0 0V7" stroke="#1b264f" stroke-width="2.2" opacity=".32" /></pattern>
          <filter id="show-card" x="-20%" y="-20%" width="140%" height="140%">
            <!-- Bare cardboard, with the darker edge of a cut. -->
            <feMorphology in="SourceAlpha" operator="erode" radius="3" result="inner" />
            <feFlood flood-color="#8d6b47" /><feComposite in2="SourceAlpha" operator="in" result="edge" />
            <feFlood flood-color="#c79f72" /><feComposite in2="inner" operator="in" result="face" />
            <feMerge><feMergeNode in="edge" /><feMergeNode in="face" /></feMerge>
          </filter>
        </svg>
        <div class="show-turn">
          <div class="show-side"><ShowProp v-for="p in FRONT.filter((p) => !p.in)" :key="p.k" :prop="p" :parts="FRONT.filter((q) => q.in === p.k)" /></div>
          <div class="show-side is-back"><ShowProp v-for="p in BACK" :key="p.k" :prop="p" :parts="[]" /></div>
        </div>
      </div>

      <div class="show-drape" /><div class="show-drape is-right" />
      <div class="show-title">
        <i /><i />
        <div class="show-card">
          <h2 class="display">{{ TITLE }}</h2>
          <p>{{ SUBTITLE }}</p>
        </div>
      </div>
      <div class="show-title is-end" :inert="!over">
        <i /><i />
        <div class="show-card">
          <p class="display">The end</p>
          <div class="show-after">
            <button type="button" class="btn btn-primary" @click.stop="again">Once more</button>
            <a :href="REPO" class="btn" rel="noopener" target="_blank" @click.stop>The source on GitHub</a>
          </div>
        </div>
      </div>
      <StageFrame />
      <div class="show-world is-pit" :style="{ transform: `translateX(-50%) scale(${scale})` }" aria-hidden="true">
        <ShowProp v-for="p in HOUSE" :key="p.k" :prop="p" :parts="[]" />
      </div>
    </div>

    <div class="show-desk">
      <p class="show-line" role="status">
        <template v-if="line">
          <strong v-if="line.act">{{ line.act }}</strong>
          <span>{{ line.text }}<template v-if="line.link">{{ ' ' }}<a :href="line.link.href" rel="noopener" target="_blank">{{ line.link.text }}</a></template></span>
        </template>
        <template v-else-if="!over && !still">{{ loud ? HUSH : BEFORE }}</template>
      </p>
      <div class="show-controls">
        <button v-if="!still" type="button" class="show-btn" :aria-label="playing ? 'Pause' : 'Play'" @click="toggle">
          <svg viewBox="0 0 24 24" aria-hidden="true"><path :d="playing ? 'M7 5h3.6v14H7zM13.4 5H17v14h-3.6z' : 'M7.5 4.5v15l12-7.5z'" /></svg>
        </button>
        <button type="button" class="show-btn" aria-label="Back a line" :disabled="now <= 0" @click="step(-1)">
          <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M17 5v14l-9-7zM5.5 5H8v14H5.5z" /></svg>
        </button>
        <button type="button" class="show-btn" aria-label="Next line" :disabled="over" @click="step(1)">
          <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M7 5v14l9-7zM16 5h2.5v14H16z" /></svg>
        </button>
        <button v-if="!still" type="button" class="show-btn" aria-label="Sound" :aria-pressed="loud" @click="toggleSound">
          <svg viewBox="0 0 24 24" aria-hidden="true">
            <path d="M4 9.5h3.5L12 5.5v13l-4.5-4H4z" />
            <path :d="loud ? 'M15 9c1.7 1.7 1.7 4.300 0 6M17.5 6.5c3 3 3 8 0 11' : 'M15.5 9.5l5 5M20.5 9.5l-5 5'" class="is-line" />
          </svg>
        </button>
        <button type="button" class="show-btn show-leave" @click="stop">Leave</button>
      </div>
      <div class="show-progress" aria-hidden="true"><i ref="bar" /></div>
    </div>
  </dialog>
</template>

<script setup lang="ts">
  /**
   * The show: how a page gets from the server to the reader, played by the paper cast in a bit over a minute.
   *
   * It is one paused gsap timeline (theatre/show/play.ts) over a list of drawings (theatre/show/cast.ts), and the
   * surtitles are plain text with a time on them (theatre/show/script.ts). Loaded only when somebody asks for it.
   *
   * With reduced motion nothing moves: every line is a still picture of the same stage, and the reader turns the page.
   */
  import type { FunctionalComponent } from 'vue'
  import { h } from 'vue'
  import StageFrame from '~/components/theatre/StageFrame.vue'
  import { BACK, FRONT, HOUSE, type Prop } from '~/theatre/show/cast'
  import { offstage } from '~/theatre/show/offstage'
  import { stagePlay } from '~/theatre/show/play'
  import { BEFORE, END, HUSH, LINES, REPO, SUBTITLE, TITLE } from '~/theatre/show/script'
  import { createSound, type Cue, type Sound } from '~/theatre/show/sound'

  const emit = defineEmits<{ close: []; /** The last line has been said. */ over: [] }>()

  const ShowProp: FunctionalComponent<{ prop: Prop; parts: Prop[] }> = ({ prop, parts }) =>
    h('div', { class: ['show-prop', `is-${prop.k}`], 'data-k': prop.k }, [
      h('div', [
        prop.art ? h('svg', { class: 'paper-art', viewBox: '0 0 10 10', width: 10, height: 10, innerHTML: prop.art }) : null,
        ...parts.map((p) => h(ShowProp, { key: p.k, prop: p, parts: [] })),
      ]),
    ])
  ShowProp.props = ['prop', 'parts']

  const dialog = useTemplateRef<HTMLDialogElement>('dialog')
  const house = useTemplateRef<HTMLElement>('house')
  const bar = useTemplateRef<HTMLElement>('bar')

  const scale = ref(1)
  const playing = ref(false)
  // Known before the first render: the dialog puts the focus on its first button. This component is never on the server.
  const still = ref(matchMedia('(prefers-reduced-motion: reduce)').matches)
  const over = ref(false)
  const loud = ref(false)
  /** The line that is up, or -1 before the first. */
  const now = ref(-1)
  const line = computed(() => (over.value ? undefined : LINES[now.value]))

  let gsap: typeof import('gsap').gsap
  let tl: gsap.core.Timeline | undefined
  let sound: Sound | undefined
  let cues: Cue[] = []
  let spread = 0
  let room = 0
  let tidy: (() => void) | undefined
  let watcher: ResizeObserver | undefined

  /** The moment a line is shown as a still: just before the next one, when its move has been made. */
  const stillAt = (i: number) => (i < 0 ? 2 : LINES[i]!.still ?? (LINES[i + 1]?.at ?? END - 2.6) - 0.35)

  function follow() {
    if (!tl) return
    const t = tl.time()
    let i = -1
    // A still is of the end of its line, so both ways of looking agree on which line it is.
    while (i + 1 < LINES.length && LINES[i + 1]!.at <= t + 0.001) i++
    now.value = i
    over.value = t >= END
    if (over.value) playing.value = false
    if (bar.value) bar.value.style.transform = `scaleX(${t / END})`
    tidy?.()
    sound?.follow(t, playing.value)
  }

  /** Builds the play for the room there is. A window that changes size gets a new one, at the same moment. */
  function build() {
    const el = house.value
    if (!el) return
    scale.value = el.clientHeight / 900
    const half = Math.min(900, el.clientWidth / scale.value / 2)
    const next = Math.round(Math.min(1.75, Math.max(1, (half - 90) / 260)) * 20) / 20
    if (tl && next === spread) {
      // A phone's address bar comes and goes: the same play, a little more or less of it to be seen.
      if (Math.abs(half - room) > 1) tidy = offstage(gsap, el, (room = half))
      follow()
      return
    }
    spread = next
    const time = tl?.time() ?? 0
    tl?.revert()
    const play = stagePlay(gsap, el, spread)
    tl = play.tl
    cues = play.cues
    tidy = offstage(gsap, el, (room = half))
    tl.eventCallback('onUpdate', follow)
    tl.time(time, true)
    if (playing.value) tl.play()
    follow()
  }

  function toggle() {
    if (!tl || still.value || over.value) return
    playing.value = !playing.value
    tl.paused(!playing.value)
    sound?.follow(tl.time(), playing.value)
  }
  function step(by: number) {
    if (!tl) return
    // Back once goes to the start of this line, and from there to the one before.
    const early = by < 0 && (over.value || (!still.value && tl.time() - (LINES[now.value]?.at ?? 0) > 1.5))
    const i = Math.max(-1, now.value + (early ? 0 : by))
    tl.time(i >= LINES.length ? END : still.value ? stillAt(i) : i < 0 ? 0 : LINES[i]!.at)
    follow()
  }
  function again() {
    over.value = false
    if (still.value) tl?.time(stillAt(-1))
    else {
      playing.value = true
      tl?.restart()
    }
    follow()
    dialog.value?.querySelector<HTMLElement>('.show-btn')?.focus()
  }
  // The button that had the focus may just have been switched off.
  watch(over, async (on) => {
    if (on) emit('over')
    await nextTick()
    if (on && !document.activeElement?.closest('.show-leave')) dialog.value?.querySelector<HTMLElement>('.show-after button')?.focus()
  })
  function toggleSound() {
    loud.value = !loud.value
    sound ??= createSound(cues)
    sound.loud(loud.value)
    if (tl) sound.follow(tl.time(), playing.value)
  }
  function stop() {
    dialog.value?.close()
  }
  function key(e: KeyboardEvent) {
    if (e.key === 'ArrowRight') step(1)
    else if (e.key === 'ArrowLeft') step(-1)
    else if (e.key === ' ' && !(e.target as HTMLElement).closest('button, a')) toggle()
    else return
    e.preventDefault()
  }

  onMounted(async () => {
    dialog.value?.showModal()
    const lib = await import('gsap')
    if (!dialog.value) return
    gsap = lib.gsap
    build()
    watcher = new ResizeObserver(build)
    watcher.observe(house.value!)
    if (still.value) {
      tl!.time(stillAt(-1))
      follow()
    } else {
      playing.value = true
      tl!.play()
    }
    // For photographing it at a given moment. Not in the built site.
    if (import.meta.dev) {
      const seek = (t: number) => {
        playing.value = false
        tl!.pause(t, false)
        follow()
      }
      Object.assign(window, { __show: { seek, end: END, cues: () => cues } })
    }
  })
  onBeforeUnmount(() => {
    watcher?.disconnect()
    tl?.kill()
    sound?.close()
  })
</script>
