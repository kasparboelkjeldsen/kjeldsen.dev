<template>
  <nav class="curtain-call on-house" aria-label="After the post">
    <PaperFigure name="valance" class="set-valance" />
    <div class="curtain-call-doors"><slot /></div>
    <div class="curtain-call-cat"><PaperFigure name="cat" /></div>
    <div class="footlights" />
  </nav>
</template>

<script setup lang="ts">
  /** The end of a post: the curtain is down, and the cat has not left. The ways on go in the slot. */
  import PaperFigure from '~/components/theatre/PaperFigure.vue'
</script>
