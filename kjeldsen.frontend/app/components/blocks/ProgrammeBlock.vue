<template>
  <section class="programme on-card">
    <h2 class="display programme-title" v-html="markText(block.properties?.title || 'The short version')" />
    <div v-if="markup" class="rte" v-html="markup" />
  </section>
</template>

<script setup lang="ts">
  /** The insert that falls out of a programme: what happens, for those who have to leave early. */
  import type { ProgrammeBlock } from '~~/types/theatre'
  import { markMarkup, markText } from '~/utils/marks'

  const props = defineProps<{ block: ProgrammeBlock }>()
  const markup = computed(() => markMarkup(props.block.properties?.text?.markup))
</script>
