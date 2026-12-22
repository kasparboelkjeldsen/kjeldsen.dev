<template>
  <figure v-if="photos.length" class="m-0" :class="{ breakout: span >= 12 }">
    <ul class="photo-wall">
      <li v-for="(photo, i) in photos" :key="photo.url" :style="{ '--tilt': `${TILT[i % TILT.length]}deg` }">
        <button type="button" class="print" :aria-label="`Open: ${label(photo)}`" aria-haspopup="dialog" @click="open(i, $event)">
          <img
            :src="square(photo, 480)"
            :srcset="WIDTHS.map((w) => `${square(photo, w)} ${w}w`).join(', ')"
            sizes="(min-width: 48rem) 13rem, 45vw"
            width="480"
            height="480"
            :alt="label(photo)"
            loading="lazy"
            decoding="async"
          >
          <span class="print-note" v-html="markText(photo.note)" />
        </button>
      </li>
    </ul>
    <figcaption v-if="caption" class="mt-5 text-center font-mono text-xs text-muted" v-html="caption" />

    <ImageLightbox
      v-if="current"
      v-model:open="opened"
      :url="current.url"
      :width="current.width"
      :height="current.height"
      :alt="label(current)"
      :caption="`${plain(current.note)} · ${at + 1} of ${photos.length}`"
      :return-focus="from"
      :steps="photos.length > 1"
      @step="step"
    />
  </figure>

  <div v-else class="frame table-frame table-empty">
    <p class="font-mono text-xs text-muted">{{ folder ? `No pictures in "${folder}".` : 'No folder picked.' }}</p>
  </div>
</template>

<script setup lang="ts">
  /**
   * A media folder as a wall of framed prints, a note under each. The pictures are put on the block by the server
   * (server/utils/photo-wall.ts). A print shows a square of its picture; opened, the whole of it fills the
   * screen, with the rest of the wall a step to either side.
   */
  import { defineAsyncComponent } from 'vue'
  import type { PhotoWallBlockElementModel } from '~~/server/delivery-api'
  import type { PhotoWallExtras, WallPhoto } from '~~/types/content'
  import { BLOCK_SPAN } from '~/utils/blocks'
  import { FORMAT } from '~/utils/images'
  import { markText } from '~/utils/marks'

  const ImageLightbox = defineAsyncComponent(() => import('~/components/blocks/ImageLightbox.vue'))

  const props = defineProps<{ block: PhotoWallBlockElementModel }>()

  const span = inject(BLOCK_SPAN, computed(() => 12))
  const folder = computed(() => props.block.properties?.folder?.[0]?.name ?? '')
  const caption = computed(() => markText(props.block.properties?.caption?.trim()))
  const photos = computed(() => (props.block.properties as PhotoWallExtras | undefined)?.photos ?? [])

  // Hung by hand, but the same way on the server, in the browser and on every visit.
  const TILT = [-1.8, 1.1, -0.5, 2, -1.2, 0.6, 1.6, -2.1, 0.3, -0.9, 1.4]
  const WIDTHS = [240, 360, 480, 720]

  /** Cut on the server. A picture far taller than wide is a screenshot of a page, and what matters is at its top. */
  function square(photo: WallPhoto, size: number) {
    const tall = !!photo.width && !!photo.height && photo.height / photo.width > 1.5
    // The exact centre is what an upload gets by itself, not something an editor has chosen.
    const chosen = photo.focal && (photo.focal.left !== 0.5 || photo.focal.top !== 0.5) ? photo.focal : null
    const focal = chosen ? `rxy=${chosen.left},${chosen.top}&` : tall ? 'rxy=0.5,0&' : ''
    return `${photo.url}${photo.url.includes('?') ? '&' : '?'}${focal}width=${size}&height=${size}&${FORMAT}`
  }

  const plain = (text: string) => text.replace(/\*\*|--/g, '')
  const label = (photo: WallPhoto) => (photo.note === photo.name ? photo.name : `${plain(photo.note)}, ${photo.name}`)

  const at = ref(-1)
  const opened = ref(false)
  const from = ref<HTMLElement | null>(null)
  const current = computed(() => photos.value[at.value] ?? null)

  async function open(i: number, event: MouseEvent) {
    from.value = event.currentTarget as HTMLElement
    at.value = i
    await nextTick()
    opened.value = true
  }

  /** Round and round: after the last comes the first. Focus goes back to whichever print is showing on close. */
  function step(by: 1 | -1) {
    at.value = (at.value + by + photos.value.length) % photos.value.length
    from.value = from.value?.closest('.photo-wall')?.querySelectorAll<HTMLElement>('.print')[at.value] ?? from.value
  }
</script>
