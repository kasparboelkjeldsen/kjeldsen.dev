<template>
  <aside class="aside" :class="[`is-${tone}`, { 'on-card': tone === 'warning' }]">
    <p v-if="title" class="display aside-title" v-html="markText(title)" />
    <div v-if="markup" class="rte" v-html="markup" />
  </aside>
</template>

<script setup lang="ts">
  /** Said from the wings: a stage direction, a note, or a warning before somebody finds the trapdoor. */
  import type { AsideBlock } from '~~/types/theatre'
  import { markMarkup, markText } from '~/utils/marks'

  const props = defineProps<{ block: AsideBlock }>()

  const markup = computed(() => markMarkup(props.block.properties?.text?.markup))
  const tone = computed(() => {
    const asked = props.block.properties?.tone?.toLowerCase()
    return asked === 'direction' || asked === 'warning' ? asked : 'note'
  })
  const title = computed(() => props.block.properties?.title || (tone.value === 'warning' ? 'Mind the trapdoor' : ''))
</script>
