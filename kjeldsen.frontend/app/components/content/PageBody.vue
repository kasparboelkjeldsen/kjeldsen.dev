<template>
  <template v-for="(part, i) in parts" :key="i">
    <template v-if="part.wall"><BlockResolver v-for="(item, b) in part.items" :key="b" :block="item.content" /></template>
    <div v-else class="sheet on-paper pb-20 md:pb-28" :class="{ 'pt-8 md:pt-12': !wide }">
      <div v-if="wide && i === 0" class="cut-line" aria-hidden="true"><PaperFigure name="scissors" /></div>
      <section :class="wide ? 'container-wide' : 'container-prose'">
        <BlockGrid :grid="{ ...grid!, items: part.items }" />
      </section>
    </div>
  </template>
</template>

<script setup lang="ts">
  /** A page's blocks, top to bottom: on sheets of paper, and what belongs on the wall of the house between them. */
  import BlockGrid from '~/components/content/BlockGrid.vue'
  import BlockResolver from '~/components/content/BlockResolver.vue'
  import PaperFigure from '~/components/theatre/PaperFigure.vue'
  import type { BlockGrid as Grid, GridItem } from '~~/types/content'

  const props = defineProps<{ grid: Grid | null; /** The width of the page, under the big stage, rather than of a text column. */ wide?: boolean }>()

  const ON_THE_WALL = ['postsBlock']

  const parts = computed(() => {
    const made: { wall: boolean; items: GridItem[] }[] = []
    for (const item of props.grid?.items ?? []) {
      const wall = ON_THE_WALL.includes(item.content?.contentType ?? '')
      const last = made.at(-1)
      if (last && last.wall === wall) last.items.push(item)
      else made.push({ wall, items: [item] })
    }
    return made
  })
</script>
