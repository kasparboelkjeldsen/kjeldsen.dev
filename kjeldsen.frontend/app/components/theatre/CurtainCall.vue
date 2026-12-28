<template>
  <nav ref="end" class="curtain-call on-house" aria-label="After the post">
    <PaperFigure name="valance" class="set-valance" />
    <div class="curtain-call-doors"><slot /></div>
    <div class="curtain-call-cat"><PaperFigure name="cat" /></div>
    <div class="footlights" />
  </nav>
</template>

<script setup lang="ts">
  /** The end of a post: the curtain is down, and the cat has not left. The ways on go in the slot. */
  import PaperFigure from '~/components/theatre/PaperFigure.vue'

  const { trackEvent } = useEngage()
  const end = ref<HTMLElement>()
  const opened = Date.now()

  // Getting here in a few seconds is scrolling, not reading.
  const READING_MS = 20_000

  let seen: IntersectionObserver | undefined
  onMounted(() => {
    seen = new IntersectionObserver((entries) => {
      if (!entries.some((e) => e.isIntersecting) || Date.now() - opened < READING_MS) return
      trackEvent('post', 'finished', location.pathname)
      seen?.disconnect()
    })
    seen.observe(end.value!)
  })
  onBeforeUnmount(() => seen?.disconnect())
</script>
