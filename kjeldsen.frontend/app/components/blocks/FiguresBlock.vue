<template>
  <figure class="numbers breakout">
    <dl class="numbers-rail">
      <!-- The number is what is read first, the label what it is of: in the markup the term comes first. -->
      <div v-for="([value, label], i) in rows" :key="i" class="numbers-card on-card">
        <dt v-html="markText(label)" />
        <dd class="display" v-html="markText(value)" />
      </div>
    </dl>
    <figcaption v-if="block.properties?.note" class="caption" v-html="markText(block.properties.note)" />
  </figure>
</template>

<script setup lang="ts">
  /** A few numbers on cards, hung from a lath like the scores at a summer fair. */
  import type { FiguresBlock } from '~~/types/theatre'
  import { markText } from '~/utils/marks'
  import { rowsOf } from '~/utils/rows'

  const props = defineProps<{ block: FiguresBlock }>()
  const rows = computed(() => rowsOf(props.block.properties?.rows))
</script>
