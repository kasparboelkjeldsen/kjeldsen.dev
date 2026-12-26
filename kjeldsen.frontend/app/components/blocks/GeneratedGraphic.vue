<template>
  <!-- The SVG is server-rendered as a still, so the picture is there before any script - and for
       readers without it. The timeline, when there is one, is bolted on after mount. With a
       description it is an image; without one it is decoration, and hidden as such rather than
       announced as an image with no name. -->
  <div
    ref="host"
    class="graphic"
    :class="{ 'is-animated': !!script, 'is-cover': fit === 'cover' }"
    @mouseenter="onHover"
    @pointerdown="onHover"
  >
    <div class="graphic-art" :role="alt ? 'img' : undefined" :aria-label="alt || undefined" :aria-hidden="alt ? undefined : 'true'" v-html="markup" />
    <!-- Only for one that goes on for a while: something that moves next to a text has to have a stop. -->
    <button v-if="long" type="button" class="graphic-stop" :aria-label="playing ? 'Stop the drawing' : 'Play the drawing'" @click="toggle" @pointerdown.stop>
      <svg viewBox="0 0 20 20" aria-hidden="true"><path :d="playing ? 'M5 4h3.5v12H5ZM11.5 4H15v12h-3.5Z' : 'M6 3.5 16 10 6 16.5Z'" /></svg>
    </button>
  </div>
</template>

<script setup lang="ts">
  /**
   * A generated graphic: inline SVG drawn by the model, animated by a GSAP timeline it also wrote.
   *
   * The script is model output, executed on the page on purpose - the editor who saved the media
   * item chose that. It is given only the <svg> element and gsap, and the generator strips script
   * elements and event attributes out of the markup.
   *
   * `trigger: 'view'` (the default, for a graphic in the reading column) plays the timeline once
   * when it scrolls into view and again on hover or tap. `trigger: 'manual'` leaves playing to the
   * parent through the exposed `replay()` - a listing card plays its picture when the whole card
   * is hovered, not just the picture - except on a device without hover, where it plays once in
   * view instead, since nothing else would ever start it. Under prefers-reduced-motion nothing
   * plays by itself; a tap still does, because then the reader asked.
   *
   * A drawing whose timeline repeats goes round as many times as it says, and gets a stop button. As a backdrop or
   * on a card it goes round once.
   *
   * `fit: 'cover'` makes the drawing fill its box and crop, for backdrops and cards.
   */
  import { coverSvg } from '~/utils/graphics'

  const props = withDefaults(
    defineProps<{
      svg: string
      script?: string | null
      alt?: string
      fit?: 'contain' | 'cover'
      trigger?: 'view' | 'manual'
    }>(),
    { fit: 'contain', trigger: 'view' }
  )

  type Timeline = {
    play(): unknown
    pause(): unknown
    restart(): unknown
    kill(): unknown
    isActive(): boolean
    progress(): number
    totalProgress(): number
    totalDuration(): number
    repeat(times: number): unknown
    eventCallback(type: 'onComplete', callback: () => void): unknown
  }

  const markup = computed(() => (props.fit === 'cover' ? coverSvg(props.svg) : props.svg))

  const host = ref<HTMLElement | null>(null)
  let timeline: Timeline | null = null
  let observer: IntersectionObserver | null = null
  let unmounted = false

  /** WCAG 2.2.2: what moves by itself for more than five seconds can be stopped. */
  const long = ref(false)
  const playing = ref(false)

  onMounted(async () => {
    if (!props.script || !host.value) return
    const svg = host.value.querySelector('svg')
    if (!svg) return

    const { gsap } = await import('gsap')
    // The chunk can arrive after the reader has navigated on. A timeline or an observer made now
    // would never be killed - the unmount hook has already run.
    if (unmounted || !host.value) return
    try {
      const build = new Function('svg', 'gsap', props.script) as (s: SVGSVGElement, g: typeof gsap) => Timeline
      timeline = build(svg, gsap)
    } catch (error) {
      console.warn('generated graphic: timeline failed to build', error)
      return
    }
    if (typeof timeline?.play !== 'function') {
      timeline = null
      return
    }
    if (props.trigger === 'manual' || props.fit === 'cover') timeline.repeat(0)
    else long.value = timeline.totalDuration() > 5
    timeline.eventCallback('onComplete', () => (playing.value = false))
    // For poking at it from devtools: document.querySelector('.graphic').__timeline.restart()
    ;(host.value as HTMLElement & { __timeline?: Timeline }).__timeline = timeline

    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) return

    const playsInView = props.trigger === 'view' || window.matchMedia('(hover: none)').matches
    if (!playsInView) return

    observer = new IntersectionObserver(
      (entries) => {
        if (!entries.some((e) => e.isIntersecting)) return
        timeline?.play()
        playing.value = true
        observer?.disconnect()
        observer = null
      },
      { threshold: 0.4 }
    )
    observer.observe(host.value)
  })

  onBeforeUnmount(() => {
    unmounted = true
    observer?.disconnect()
    observer = null
    timeline?.kill()
    timeline = null
  })

  function replay() {
    timeline?.restart()
    playing.value = !!timeline
  }

  /** Again, when it has finished. One that is going is left to, and one that was stopped stays stopped. */
  function onHover() {
    const at = timeline?.totalProgress()
    if (props.trigger === 'view' && (at === 0 || at === 1)) replay()
  }

  function toggle() {
    if (!timeline) return
    if (timeline.totalProgress() === 1) return replay()
    playing.value = !playing.value
    if (playing.value) timeline.play()
    else timeline.pause()
  }

  defineExpose({ replay })
</script>
