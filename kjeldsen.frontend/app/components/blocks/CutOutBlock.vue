<template>
  <section class="cut-out" :class="{ 'has-figure': figure }">
    <PaperFigure v-if="figure" :name="figure" class="cut-out-figure" preserveAspectRatio="xMidYMax meet" />
    <div class="cut-out-card on-card" :class="paper && `is-${paper}`">
      <h3 v-if="block.properties?.title" class="display" v-html="markText(block.properties.title)" />
      <div v-if="markup" class="rte" v-html="markup" />
    </div>
  </section>
</template>

<script setup lang="ts">
  /** A piece to cut out along the dashes: a figure, and a few words on the paper it stands on. */
  import type { CutOutBlock } from '~~/types/theatre'
  import PaperFigure from '~/components/theatre/PaperFigure.vue'
  import { figureOf } from '~/theatre/figures'
  import { markMarkup, markText } from '~/utils/marks'

  const PAPERS = ['sky', 'rose', 'blush', 'gold', 'white']

  const props = defineProps<{ block: CutOutBlock }>()

  const markup = computed(() => markMarkup(props.block.properties?.text?.markup))
  const figure = computed(() => figureOf(props.block.properties?.figure))
  // No choice is a choice too: the stylesheet deals the papers out in turn.
  const paper = computed(() => {
    const asked = props.block.properties?.paper?.toLowerCase() ?? ''
    return PAPERS.includes(asked) ? asked : null
  })
</script>
