<template>
  <section class="stage" :class="{ 'is-empty': scene === 'empty', 'is-closing': closing }" :aria-label="scene === 'empty' ? undefined : 'A paper theatre'" @pointermove="move" @pointerleave="rest">
    <template v-if="scene === 'home'">
      <div class="stage-layer" style="--d: 3"><Art :art="STAGE.sky" /></div>
      <div class="stage-layer is-cut" style="--d: 7"><Art :art="STAGE.clouds" /></div>
      <div class="stage-layer is-cut" style="--d: 10"><Art :art="STAGE.hills" /></div>
      <div class="stage-layer is-cut stage-palm" style="--d: 15"><Art :art="STAGE.palm" /></div>
      <div class="stage-layer is-cut stage-hotel" style="--d: 15"><Art :art="STAGE.hotel" /></div>
    </template>
    <div v-else class="stage-beam" />
    <div class="stage-layer"><Art :art="STAGE.floor" /></div>
    <div v-if="scene === 'empty'" class="stage-layer"><Art :art="BEAM" /></div>

    <!-- The title hangs on the stage. Plain text that markText has escaped and marked up. -->
    <div class="stage-banner" style="--d: 19">
      <i /><i />
      <div class="stage-cloth"><h1 class="stage-title" v-html="title" /></div>
    </div>

    <div v-if="scene === 'home' && bell" class="stage-actor is-robot" :class="{ 'is-bowing': bowing }"><i><PaperFigure name="robot" stick /></i></div>
    <div class="stage-actor is-cat"><i><PaperFigure name="cat" stick /></i></div>
    <button v-if="scene === 'home' && bell" type="button" class="stage-actor is-bell" :class="{ 'is-bowing': bowing }" aria-label="Ring the bell and start the play" @pointerenter="fetchShow" @focus="fetchShow" @click="ring">
      <span class="stage-sign" :class="{ 'is-up': sign }"><svg class="paper-art" :viewBox="SIGN_BOX" aria-hidden="true" v-html="SIGN" /></span>
      <i><PaperFigure name="bell" stick /></i>
    </button>

    <div class="stage-drape" /><div class="stage-drape is-right" />
    <StageFrame />
  </section>
</template>

<script setup lang="ts">
  /**
   * The big stage: the Stage Hero and, empty but for the cat, the page for an address with nothing on it.
   *
   * The curtain opens and the cast steps up in CSS alone, so it plays without script. The pointer moves the layers
   * against each other: two custom properties on the element, no Vue render. The bell rings (`rung` counts the times),
   * everyone bows, except one, the curtain falls, and the show starts (composables/useShow.ts).
   */
  import { h, type FunctionalComponent } from 'vue'
  import PaperFigure from '~/components/theatre/PaperFigure.vue'
  import StageFrame from '~/components/theatre/StageFrame.vue'
  import { SIGN, SIGN_BOX } from '~/theatre/sign'
  import { STAGE } from '~/theatre/stage'

  const props = withDefaults(defineProps<{ /** Already marked up - see utils/marks.ts. */ title: string; scene?: 'home' | 'empty'; /** The robot, and the bell that starts the play. */ bell?: boolean }>(), { scene: 'home', bell: true })
  const rung = defineModel<number>('rung', { default: 0 })

  const Art: FunctionalComponent<{ art: string }> = (p) => h('svg', { class: 'paper-art', viewBox: '0 0 1800 900', 'aria-hidden': 'true', innerHTML: p.art })
  Art.props = ['art']

  const BEAM = '<ellipse cx="1130" cy="852" rx="250" ry="42" fill="#ecd3a0" opacity=".85"/><path d="M1010-60L880 852A250 42 0 0 0 1380 852L1130-60Z" fill="#ecd3a0" opacity=".2"/>'

  const show = useShow()
  const bowing = ref(false)
  const closing = ref(false)
  let timers: ReturnType<typeof setTimeout>[] = []
  const wait = (ms: number, then: () => void) => timers.push(setTimeout(then, ms))
  /** A hand on the bell is reason enough to get the show ready. */
  const fetchShow = () => void import('~/components/theatre/TheShow.vue')

  function ring() {
    if (bowing.value || closing.value) return
    rung.value++
    sign.value = false
    fetchShow()
    if (matchMedia('(prefers-reduced-motion: reduce)').matches) return show.open()
    bowing.value = true
    wait(1000, () => {
      bowing.value = false
      closing.value = true
    })
    // The show opens on the same curtain, closed.
    wait(1750, show.open)
  }
  watch(show.playing, (on) => {
    if (!on) closing.value = false
  })

  /** The card by the bell comes and goes, and stays down while there is a show. */
  const sign = ref(false)
  let turn: ReturnType<typeof setTimeout>
  function takeTurns() {
    sign.value = !sign.value && !bowing.value && !closing.value && !show.playing.value
    turn = setTimeout(takeTurns, sign.value ? 8000 : 10000)
  }
  onMounted(() => {
    if (props.scene === 'home' && props.bell) turn = setTimeout(takeTurns, 3000)
  })

  let frame = 0
  function move(e: PointerEvent) {
    if (e.pointerType !== 'mouse' || frame) return
    const el = e.currentTarget as HTMLElement
    frame = requestAnimationFrame(() => {
      frame = 0
      const box = el.getBoundingClientRect()
      el.style.setProperty('--mx', (((e.clientX - box.left) / box.width) * 2 - 1).toFixed(3))
      el.style.setProperty('--my', (((e.clientY - box.top) / box.height) * 2 - 1).toFixed(3))
    })
  }
  function rest(e: PointerEvent) {
    const el = e.currentTarget as HTMLElement
    el.style.removeProperty('--mx')
    el.style.removeProperty('--my')
  }
  onBeforeUnmount(() => {
    timers.forEach(clearTimeout)
    clearTimeout(turn)
    cancelAnimationFrame(frame)
  })
</script>
