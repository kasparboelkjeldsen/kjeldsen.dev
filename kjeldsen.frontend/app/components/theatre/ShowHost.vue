<template>
  <TheShow v-if="playing" @close="end" @over="trackEvent('show', 'finished')" />
</template>

<script setup lang="ts">
  /** Waits for somebody to ask for the show, in any of the ways of useShow.ts. Sits in the layout. */
  const { playing, open, close } = useShow()
  const { trackEvent } = useEngage()
  const TheShow = defineAsyncComponent(() => import('~/components/theatre/TheShow.vue'))

  const HASH = '#show'

  function click(e: MouseEvent) {
    if (e.button || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return
    const link = (e.target as Element | null)?.closest?.('a')
    if (!link || link.hash !== HASH || link.origin !== location.origin || link.pathname !== location.pathname) return
    e.preventDefault()
    open()
  }
  /** Somebody was sent a link to the show itself. */
  function arrive() {
    if (location.hash === HASH) open()
  }
  function end() {
    close()
    if (location.hash === HASH) history.replaceState(history.state, '', location.pathname + location.search)
  }

  watch(playing, (on) => on && trackEvent('show', 'started'))

  onMounted(() => {
    // Before the router sees the click, or it would look for an element to scroll to.
    document.addEventListener('click', click, true)
    window.addEventListener('hashchange', arrive)
    arrive()
  })
  onBeforeUnmount(() => {
    document.removeEventListener('click', click, true)
    window.removeEventListener('hashchange', arrive)
  })
</script>
