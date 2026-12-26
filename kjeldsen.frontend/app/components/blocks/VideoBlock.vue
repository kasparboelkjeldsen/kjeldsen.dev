<template>
  <figure v-if="src" class="video m-0 breakout">
    <!-- Nothing is fetched but the poster until somebody presses play. -->
    <video
      class="screen"
      :src="src"
      :poster="still ?? undefined"
      :style="{ aspectRatio: shape }"
      :aria-label="title ?? 'Video'"
      :aria-describedby="text ? described : undefined"
      controls
      playsinline
      preload="none"
    />
    <figcaption v-if="title || text" class="caption">
      <strong v-if="title">{{ title }}</strong>
      <span v-if="text" :id="described">{{ text }}</span>
    </figcaption>
  </figure>
</template>

<script setup lang="ts">
  /**
   * A video of our own: an MP4 from the media library, so from blob storage. It goes out through `/api/media`
   * like a picture does, and Cloudflare keeps it (server/api/media).
   */
  import type { VideoBlock } from '~~/types/theatre'
  import { withWidth } from '~/utils/images'

  const props = defineProps<{ block: VideoBlock }>()

  const described = useId()
  const src = computed(() => props.block.properties?.video?.[0]?.url ?? null)
  const poster = computed(() => props.block.properties?.poster?.[0] ?? null)
  const still = computed(() => (poster.value?.url ? withWidth(poster.value.url, 1600) : null))
  // Umbraco does not measure a video. The poster is a frame of it, so its shape is the video's.
  const shape = computed(() => {
    const { width, height } = poster.value ?? {}
    return width && height ? `${width} / ${height}` : '16 / 9'
  })
  const title = computed(() => props.block.properties?.title || null)
  const text = computed(() => props.block.properties?.text || null)
</script>
