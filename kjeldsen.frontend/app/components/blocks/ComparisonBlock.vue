<template>
  <figure class="versus breakout">
    <div v-for="side in sides" :key="side.at" class="versus-side" :class="`is-${side.at}`">
      <PaperFigure v-if="side.figure" :name="side.figure" class="versus-figure" preserveAspectRatio="xMidYMax meet" />
      <div class="versus-card on-card">
        <h3 class="display" v-html="markText(side.title)" />
        <div class="rte" v-html="markMarkup(side.markup)" />
      </div>
    </div>
    <figcaption v-if="block.properties?.note" class="caption" v-html="markText(block.properties.note)" />
  </figure>
</template>

<script setup lang="ts">
  /** A two-hander: two things, face to face on the same boards. */
  import type { ComparisonBlock } from '~~/types/theatre'
  import PaperFigure from '~/components/theatre/PaperFigure.vue'
  import { figureOf } from '~/theatre/figures'
  import { markMarkup, markText } from '~/utils/marks'

  const props = defineProps<{ block: ComparisonBlock }>()

  const sides = computed(() => {
    const p = props.block.properties
    return [
      { at: 'left', title: p?.leftTitle, markup: p?.leftText?.markup, figure: figureOf(p?.leftFigure) },
      { at: 'right', title: p?.rightTitle, markup: p?.rightText?.markup, figure: figureOf(p?.rightFigure) },
    ]
  })
</script>
