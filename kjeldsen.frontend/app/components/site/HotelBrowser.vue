<template>
  <div ref="shell" class="frame hotel-window" :class="{ 'is-ready': ready }">
    <!-- Where the list beside the window has no room - a phone, or full screen - the hotels are a select. -->
    <div class="hotel-pick">
      <button type="button" class="hotel-btn" :aria-label="`Previous hotel: ${neighbour(-1).name}`" :title="neighbour(-1).name" @click="emit('select', neighbour(-1).slug)">
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
          <path d="M15 5l-7 7 7 7" />
        </svg>
      </button>
      <select class="hotel-select" aria-label="Hotel" :value="hotel.slug" @change="emit('select', ($event.target as HTMLSelectElement).value)">
        <option v-for="h in hotels" :key="h.slug" :value="h.slug">{{ optionText(h) }}</option>
      </select>
      <p class="hotel-name">{{ hotel.name }}</p>
      <button type="button" class="hotel-btn" :aria-label="`Next hotel: ${neighbour(1).name}`" :title="neighbour(1).name" @click="emit('select', neighbour(1).slug)">
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
          <path d="M9 5l7 7-7 7" />
        </svg>
      </button>
    </div>

    <div class="hotel-tools">
      <div class="human-vote-tabs hotel-tabs" role="group" aria-label="Pages of this hotel">
        <button v-for="p in pages" :key="p.path" type="button" class="human-vote-tab" :aria-pressed="!wandered && path === p.path" @click="visit(p.path)">
          {{ p.label }}
        </button>
      </div>
      <p class="hotel-address" :title="address"><span class="sr-only">Address: </span>{{ address }}</p>
      <div class="human-vote-tabs hotel-widths" role="group" aria-label="Width of the screen">
        <button v-for="w in WIDTHS" :key="w.id" type="button" class="human-vote-tab" :aria-pressed="width === w.id" @click="width = w.id">
          {{ w.label }}
        </button>
      </div>
      <a class="hotel-btn" :href="url" target="_blank" rel="noopener noreferrer" aria-label="Open in a new tab" title="Open in a new tab">
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
          <path d="M14 4h6v6M20 4l-9 9M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5" />
        </svg>
      </a>
      <button v-if="canFill" type="button" class="hotel-btn" :aria-label="filled ? 'Leave full screen' : 'Full screen'" :title="filled ? 'Leave full screen' : 'Full screen'" @click="fill">
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
          <path v-if="filled" d="M9 4v5H4M15 20v-5h5M4 9l5 0M15 15l5 0" />
          <path v-else d="M15 4h5v5M9 20H4v-5" />
        </svg>
      </button>
    </div>

    <!-- The box has its size from the stylesheet, so nothing moves when the frame arrives in it. -->
    <div ref="stage" class="hotel-stage" :class="{ 'is-phone': width === 'phone' }">
      <p v-if="!shown" class="hotel-wait" aria-hidden="true">Opening {{ hotel.name }} …</p>
      <!-- A new element per visit rather than a new src: that keeps the visits out of the browser's history, and it
           means the first load of an element is the page asked for and any later one is the visitor following a link. -->
      <iframe
        v-if="ready && box.width"
        :key="visits"
        :src="url"
        :title="`The hotel built by ${hotel.name}`"
        :sandbox="HOTEL_SANDBOX"
        referrerpolicy="no-referrer"
        class="hotel-frame"
        :class="{ 'is-shown': shown }"
        :style="frameStyle"
        @load="onLoad"
      />
    </div>
    <p class="sr-only" aria-live="polite">{{ ready ? `Showing the hotel built by ${hotel.name}` : '' }}</p>
  </div>
</template>

<script setup lang="ts">
  /**
   * A browser window with one of the hotels in it. The hotels are sandboxed and have no origin (shared/hotel-sites.ts),
   * so nothing can be asked of the frame: not where it is, nor what it shows. The address is therefore the page last
   * opened from here, and says so once the visitor has followed a link inside it.
   */
  import { HOTEL_SANDBOX, HOTEL_SITES } from '~~/shared/hotel-sites'
  import { costText, votesText, type Hotel } from '~~/shared/hotels'

  const props = defineProps<{
    hotels: Hotel[]
    hotel: Hotel
    /** False until the browser knows which hotel the address asks for; no hotel is loaded before that. */
    ready: boolean
  }>()
  const emit = defineEmits<{ select: [slug: string] }>()

  const WIDTHS = [
    { id: 'desktop', label: 'Desktop' },
    { id: 'phone', label: 'Phone' },
  ] as const
  // Where there is less room than this the desktop site is drawn at this width and scaled down.
  const DESKTOP_PX = 1280
  const PHONE_PX = 390
  // A page that is still waiting for its last picture has long had something to look at.
  const SHOW_AFTER_MS = 1200

  const optionText = (h: Hotel) => [h.name, votesText(h) ?? 'not in the vote', costText(h)].filter(Boolean).join(' · ')

  /** Round and round: after the last comes the first. */
  function neighbour(by: 1 | -1): Hotel {
    const at = props.hotels.findIndex((h) => h.slug === props.hotel.slug)
    return props.hotels[(at + by + props.hotels.length) % props.hotels.length] ?? props.hotel
  }

  const pages = computed(() => {
    const { start, guest, cactus, danish } = props.hotel.site
    return [
      { label: 'Front page', path: start },
      { label: 'A guest', path: guest },
      { label: 'Cactus Wing', path: cactus },
      { label: 'Danish', path: danish },
    ].filter((p): p is { label: string; path: string } => !!p.path)
  })

  const path = ref(props.hotel.site.start)
  const visits = ref(0)
  const loaded = ref(false)
  const shown = ref(false)
  const wandered = ref(false)

  const url = computed(() => `${HOTEL_SITES}/${props.hotel.slug}/${path.value}`)
  const address = computed(() => {
    const at = `${props.hotel.slug}/${path.value.replace(/(^|\/)index\.html$/, '$1')}`
    return wandered.value ? `somewhere past ${at}` : at
  })

  let showTimer: ReturnType<typeof setTimeout> | undefined

  function visit(to: string) {
    path.value = to
    visits.value++
    loaded.value = false
    shown.value = false
    wandered.value = false
    clearTimeout(showTimer)
    showTimer = setTimeout(() => (shown.value = true), SHOW_AFTER_MS)
  }

  function onLoad() {
    if (loaded.value) wandered.value = true
    loaded.value = true
    shown.value = true
  }

  // Before the render, so the frame never sees one hotel's name with another's page.
  watch(
    () => [props.hotel.slug, props.ready] as const,
    ([, ready]) => {
      if (ready) visit(props.hotel.site.start)
      else path.value = props.hotel.site.start
    }
  )

  // ------------------------------------------------------------------ width

  const width = ref<'desktop' | 'phone'>('desktop')
  const stage = ref<HTMLElement | null>(null)
  const box = ref({ width: 0, height: 0 })

  const frameStyle = computed(() => {
    const { width: w, height: h } = box.value
    if (width.value === 'phone') return { width: `${Math.min(PHONE_PX, w)}px`, height: `${h}px` }
    const scale = Math.min(1, w / DESKTOP_PX)
    return { width: `${w / scale}px`, height: `${h / scale}px`, transform: scale < 1 ? `scale(${scale})` : 'none' }
  })

  // ------------------------------------------------------------------ full screen

  const shell = ref<HTMLElement | null>(null)
  // An iPhone gives full screen to video only. The new tab does the job there.
  const canFill = ref(false)
  const filled = ref(false)

  function fill() {
    // Refused (no gesture, a policy): the window stays as it is.
    if (filled.value) void document.exitFullscreen().catch(() => {})
    else void shell.value?.requestFullscreen().catch(() => {})
  }
  const onFill = () => (filled.value = document.fullscreenElement === shell.value)

  let observer: ResizeObserver | null = null

  onMounted(() => {
    canFill.value = document.fullscreenEnabled
    document.addEventListener('fullscreenchange', onFill)
    if (matchMedia('(max-width: 47.999rem)').matches) width.value = 'phone'
    observer = new ResizeObserver((entries) => {
      const { width: w, height: h } = entries.at(-1)!.contentRect
      box.value = { width: w, height: h }
    })
    if (stage.value) observer.observe(stage.value)
  })
  onBeforeUnmount(() => {
    observer?.disconnect()
    clearTimeout(showTimer)
    document.removeEventListener('fullscreenchange', onFill)
  })
</script>

<style scoped>
  .hotel-window {
    display: flex;
    flex-direction: column;
    min-width: 0;
    height: 100%;
  }
  .hotel-window:fullscreen {
    border: 0;
    border-radius: 0;
  }

  .hotel-pick,
  .hotel-tools {
    display: flex;
    flex: none;
    align-items: center;
    gap: 0.5rem;
    padding: 0.5rem 0.6rem;
    border-bottom: 1px solid var(--color-line);
    background: var(--color-surface-2);
  }
  /* Rendered with the first hotel in it, which need not be the one in the address. */
  .hotel-window:not(.is-ready) :is(.hotel-pick, .hotel-tools) > * {
    visibility: hidden;
  }

  .hotel-btn {
    display: flex;
    flex: none;
    align-items: center;
    justify-content: center;
    width: 2.25rem;
    height: 2.25rem;
    border-radius: 999px;
    border: 1px solid var(--color-line);
    color: var(--color-fg-2);
    cursor: pointer;
    transition:
      color 0.25s ease,
      border-color 0.25s ease,
      background-color 0.25s ease;
  }
  .hotel-btn:hover {
    color: var(--color-fg);
    border-color: var(--color-line-2);
    background: rgb(125 211 252 / 0.12);
  }

  /* 16px, or an iPhone zooms the page when the select is opened. */
  .hotel-select {
    flex: 1;
    min-width: 0;
    height: 2.25rem;
    padding-inline: 0.75rem;
    border: 1px solid var(--color-line);
    border-radius: 999px;
    background: var(--color-surface);
    color: var(--color-fg);
    font-size: 1rem;
    text-overflow: ellipsis;
  }
  .hotel-name {
    display: none;
    flex: 1;
    min-width: 0;
    text-align: center;
    font-family: var(--font-display);
    font-size: 1.25rem;
    line-height: 1.2;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .hotel-tabs {
    min-width: 0;
    overflow-x: auto;
    scrollbar-width: none;
  }
  .hotel-tabs > * {
    flex: none;
  }
  .hotel-address {
    display: none;
    flex: 1;
    min-width: 0;
    padding: 0.5rem 0.9rem;
    border-radius: 999px;
    background: var(--color-ink);
    font-family: var(--font-mono);
    font-size: 0.75rem;
    line-height: 1.4;
    color: var(--color-fg-2);
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
  .hotel-widths {
    display: none;
  }

  .hotel-stage {
    position: relative;
    flex: 1;
    min-height: 0;
    overflow: hidden;
    background: var(--color-ink);
  }
  .hotel-wait {
    position: absolute;
    inset: 0;
    display: grid;
    place-items: center;
    font-family: var(--font-mono);
    font-size: 0.75rem;
    color: var(--color-muted);
  }
  /* The hotels expect a browser's white page under them, not this site's dark one. */
  .hotel-frame {
    position: absolute;
    top: 0;
    left: 0;
    display: block;
    border: 0;
    background: white;
    color-scheme: light;
    transform-origin: top left;
    opacity: 0;
    transition: opacity 0.3s ease;
  }
  .hotel-frame.is-shown {
    opacity: 1;
  }
  .hotel-stage.is-phone .hotel-frame {
    left: 50%;
    translate: -50% 0;
  }

  @media (min-width: 48rem) {
    .hotel-widths {
      display: flex;
    }
    .hotel-address {
      display: block;
    }
  }
  /* The list is beside the window from here on (app/pages/hotels.vue). */
  @media (min-width: 64rem) {
    .hotel-window:not(:fullscreen) .hotel-select {
      display: none;
    }
    .hotel-window:not(:fullscreen) .hotel-name {
      display: block;
    }
  }
  @media (max-width: 47.999rem) {
    .hotel-tools {
      justify-content: space-between;
    }
  }
  @media (prefers-reduced-motion: reduce) {
    .hotel-frame,
    .hotel-btn {
      transition: none;
    }
  }
</style>
