<template>
  <div>
    <SmallStage :image="image" :graphic="graphic" />

    <div class="sheet on-paper">
      <header class="programme-head">
        <h1 class="rise" v-html="titleHtml(p.title)" />
        <div v-if="lede" class="lede rise" style="--d: 80ms" v-html="lede" />
        <slot />
      </header>
    </div>
  </div>
</template>

<script setup lang="ts">
  /** The top of a page on a small stage, with a picture as its backdrop. What a post opens on, by itself. */
  import SmallStage from '~/components/theatre/SmallStage.vue'
  import type { PictureHeroBlock } from '~~/types/theatre'
  import { generatedGraphicOf } from '~/utils/graphics'
  import { markMarkup } from '~/utils/marks'
  import { titleHtml } from '~/utils/titles'

  const props = defineProps<{ block: PictureHeroBlock }>()

  const p = computed(() => props.block.properties ?? {})
  const lede = computed(() => markMarkup(p.value.lede?.markup))
  const graphic = computed(() => generatedGraphicOf(p.value.image?.[0]))
  const image = computed(() => (graphic.value ? null : p.value.image?.[0]?.url || null))
</script>
