<template>
  <component :is="kinds[hero.contentType]" :block="hero"><slot /></component>
</template>

<script setup lang="ts">
  /** The top of a page. Imported outright, not as chunks: every page has one, and it is the first thing on it. */
  import PictureHeroBlock from '~/components/blocks/PictureHeroBlock.vue'
  import StageHeroBlock from '~/components/blocks/StageHeroBlock.vue'
  import WallHeroBlock from '~/components/blocks/WallHeroBlock.vue'
  import type { HeroBlock } from '~~/types/theatre'

  defineProps<{ hero: HeroBlock }>()

  const kinds = { stageHeroBlock: StageHeroBlock, wallHeroBlock: WallHeroBlock, pictureHeroBlock: PictureHeroBlock } as Record<string, Component>
</script>
