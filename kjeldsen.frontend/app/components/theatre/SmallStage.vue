<template>
  <div class="set" aria-hidden="true">
    <div class="set-inner">
      <div class="set-backdrop">
        <GeneratedGraphic v-if="graphic" :svg="graphic.svg" :script="graphic.script" fit="cover" />
        <img v-else-if="image" :src="withWidth(image, 1200)" :srcset="cmsSrcset(image)" sizes="(min-width: 68rem) 60rem, 92vw" alt="" fetchpriority="high" decoding="async">
      </div>
      <div class="set-floor" />
      <div class="stage-drape" /><div class="stage-drape is-right" />
      <svg v-for="side in ['', 'is-right']" :key="side" class="paper-art set-curtain" :class="side" viewBox="0 0 330 900" preserveAspectRatio="none" v-html="STAGE.curtain" />
      <PaperFigure name="valance" class="set-valance" />
    </div>
  </div>
</template>

<script setup lang="ts">
  /** What a post opens on: its list picture, a photo or a drawing, as the backdrop of a small stage. */
  import GeneratedGraphic from '~/components/blocks/GeneratedGraphic.vue'
  import PaperFigure from '~/components/theatre/PaperFigure.vue'
  import { STAGE } from '~/theatre/stage'
  import type { GeneratedGraphic as Graphic } from '~/utils/graphics'
  import { cmsSrcset, withWidth } from '~/utils/images'

  defineProps<{ graphic?: Graphic | null; image?: string | null }>()
</script>
