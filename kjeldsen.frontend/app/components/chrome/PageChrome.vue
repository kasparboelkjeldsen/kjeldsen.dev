<template>
  <PageHero :hero="hero" />
  <PageBody :grid="gridOf(content)" :wide="hero.contentType === 'stageHeroBlock'" />
</template>

<script setup lang="ts">
  /** A page: its hero, then its blocks. */
  import PageBody from '~/components/content/PageBody.vue'
  import PageHero from '~/components/content/PageHero.vue'
  import { gridOf, heroOf, type PageContent } from '~~/types/content'
  import type { HeroBlock } from '~~/types/theatre'

  const props = defineProps<{ content: PageContent }>()

  const hero = computed<HeroBlock>(() => heroOf(props.content) ?? { contentType: 'wallHeroBlock', id: '', properties: { title: props.content.name } })
</script>
