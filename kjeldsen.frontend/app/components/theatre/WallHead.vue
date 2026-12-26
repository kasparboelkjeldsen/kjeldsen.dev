<template>
  <header class="wall-head">
    <PaperFigure name="valance" class="set-valance" />
    <h1 class="rise" v-html="title" />
    <div v-if="lede || $slots.lede" class="rise" style="--d: 90ms">
      <slot name="lede"><p class="lede">{{ lede }}</p></slot>
    </div>
  </header>
</template>

<script setup lang="ts">
  /** The top of a page that is not a post: the title under the valance, on the wall of the house. */
  import PaperFigure from '~/components/theatre/PaperFigure.vue'

  defineProps<{ /** Already marked up - see utils/marks.ts. */ title: string; lede?: string }>()
</script>
