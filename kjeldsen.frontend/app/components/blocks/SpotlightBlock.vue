<template>
  <section class="spotlight on-card">
    <!-- Editors' icons are logos, mostly dark artwork on transparency: they get a white mount. -->
    <div v-if="icon" class="spotlight-icon">
      <img :src="icon" alt="" width="64" height="64" class="aspect-square w-full object-contain" loading="lazy">
    </div>

    <div class="min-w-0 flex-1">
      <h2 v-if="block.properties?.header" class="display" v-html="header" />
      <div v-if="markup" class="rte" v-html="markup" />
    </div>
  </section>
</template>

<script setup lang="ts">
  import type { SpotlightBlockElementModel } from '~~/server/delivery-api'
  import { markMarkup, markText } from '~/utils/marks'
  import { withWidth } from '~/utils/images'

  const props = defineProps<{ block: SpotlightBlockElementModel }>()

  const header = computed(() => markText(props.block.properties?.header))
  const markup = computed(() => markMarkup(props.block.properties?.text?.markup))

  // Media picker properties arrive as an array even when the editor picks one item.
  const icon = computed(() => {
    const url = props.block.properties?.iconImage?.[0]?.url
    return url ? withWidth(url, 160) : ''
  })
</script>
