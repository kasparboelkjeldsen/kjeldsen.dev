<template>
  <dl class="entry">
    <dt>
      <span class="display entry-word" v-html="markText(block.properties?.word)" />
      <span v-if="block.properties?.sound" class="entry-sound">[{{ block.properties.sound }}]</span>
      <span v-if="block.properties?.kind" class="entry-kind">{{ block.properties.kind }}</span>
    </dt>
    <dd class="rte" v-html="markup" />
  </dl>
</template>

<script setup lang="ts">
  /** A word and what it means here, the way a dictionary has it. */
  import type { EntryBlock } from '~~/types/theatre'
  import { markMarkup, markText } from '~/utils/marks'

  const props = defineProps<{ block: EntryBlock }>()
  const markup = computed(() => markMarkup(props.block.properties?.text?.markup))
</script>
