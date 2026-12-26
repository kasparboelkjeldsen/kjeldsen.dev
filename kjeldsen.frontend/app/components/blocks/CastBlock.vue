<template>
  <section class="cast">
    <h3 class="display cast-title" v-html="markText(block.properties?.title || 'The cast')" />
    <dl class="cast-list">
      <div v-for="([name, role], i) in rows" :key="i" class="cast-row">
        <dt v-html="markText(name)" />
        <dd v-html="markText(role)" />
      </div>
    </dl>
    <p v-if="block.properties?.note" class="caption" v-html="markText(block.properties.note)" />
  </section>
</template>

<script setup lang="ts">
  /** Who plays whom, with the dots in between. */
  import type { CastBlock } from '~~/types/theatre'
  import { markText } from '~/utils/marks'
  import { rowsOf } from '~/utils/rows'

  const props = defineProps<{ block: CastBlock }>()
  const rows = computed(() => rowsOf(props.block.properties?.rows))
</script>
