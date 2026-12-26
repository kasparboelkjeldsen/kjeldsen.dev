<template>
  <header class="act breakout" :class="{ 'has-figure': figure }">
    <div class="act-words">
      <h2 v-if="title" :id="id || undefined" class="display act-title scroll-mt-24" v-html="title" />
      <p v-if="block.properties?.text" class="act-text" v-html="markText(block.properties.text)" />
    </div>
    <PaperFigure v-if="figure" :name="figure" class="act-figure" preserveAspectRatio="xMidYMax meet" />
    <div class="act-boards" />
  </header>
</template>

<script setup lang="ts">
  /**
   * Opens a section of a page: a second-level heading with its figure on a strip of stage. The outline of a post
   * links to it like it does to a heading (PostOutline.vue).
   */
  import type { ActBlock } from '~~/types/theatre'
  import PaperFigure from '~/components/theatre/PaperFigure.vue'
  import { figureOf } from '~/theatre/figures'
  import { markText } from '~/utils/marks'
  import { slugify } from '~/utils/slug'

  const props = defineProps<{ block: ActBlock }>()

  const title = computed(() => markText(props.block.properties?.title))
  const id = computed(() => slugify(props.block.properties?.title))
  const figure = computed(() => figureOf(props.block.properties?.figure))
</script>
