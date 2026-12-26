<template>
  <button type="button" class="house-lights" :aria-pressed="down" aria-label="Dim the house lights" :title="down ? 'House lights up' : 'House lights down'" @click="toggle">
    <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
      <path class="rays" d="M12 1.5v1.8M4.6 4.1l1.3 1.3M19.4 4.1l-1.3 1.3M1.8 11h1.8M20.4 11h1.8" />
      <path class="bulb" fill="currentColor" d="M12 5.6a5.4 5.4 0 0 0-3.2 9.7c.6.5.9 1.1.9 1.8h4.6c0-.7.3-1.3.9-1.8A5.4 5.4 0 0 0 12 5.6Z" />
      <path d="M9.9 19.6h4.2M10.8 22h2.4" />
    </svg>
  </button>
</template>

<script setup lang="ts">
  /**
   * The house lights: up, the page is paper; down, the paper is dark enough to read in bed. Kept in this browser.
   * The class is on <html> before the first paint (the inline script in nuxt.config.ts), so the state is read from
   * there after mounting: the server does not know it.
   */
  const down = ref(false)
  onMounted(() => (down.value = document.documentElement.classList.contains('lights-down')))

  function toggle() {
    down.value = document.documentElement.classList.toggle('lights-down')
    try {
      localStorage.setItem('house-lights', down.value ? 'down' : 'up')
    } catch {
      // Storage is off: the choice lasts as long as the page does.
    }
  }
</script>
