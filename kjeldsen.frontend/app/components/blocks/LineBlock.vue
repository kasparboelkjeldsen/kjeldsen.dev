<template>
  <figure v-if="markup" class="line" :class="`is-${look}`">
    <PaperFigure v-if="figure" :name="figure" class="line-figure" />
    <div class="line-paper" :class="{ 'on-card': look !== 'epigraph' }">
      <blockquote class="line-text" v-html="markup" />
      <figcaption v-if="block.properties?.who" class="line-who" v-html="markText(block.properties.who)" />
    </div>
  </figure>
</template>

<script setup lang="ts">
  /** One line that stands alone: an epigraph over a post, something somebody on the stage says, or a letter. */
  import type { LineBlock } from '~~/types/theatre'
  import PaperFigure from '~/components/theatre/PaperFigure.vue'
  import { figureOf } from '~/theatre/figures'
  import { markMarkup, markText } from '~/utils/marks'

  const props = defineProps<{ block: LineBlock }>()

  const markup = computed(() => markMarkup(props.block.properties?.text?.markup))
  const look = computed(() => {
    const asked = props.block.properties?.look?.toLowerCase()
    return asked === 'spoken' || asked === 'letter' ? asked : 'epigraph'
  })
  const figure = computed(() => figureOf(props.block.properties?.figure))
</script>
