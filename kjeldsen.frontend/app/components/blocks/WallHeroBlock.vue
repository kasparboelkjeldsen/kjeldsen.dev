<template>
  <WallHead :title="markText(p.title)">
    <template v-if="lede || p.links?.length" #lede>
      <div v-if="lede" class="rte" v-html="lede" />
      <div v-if="p.links?.length" class="mt-7 flex flex-wrap justify-center gap-4"><HeroLinks :links="p.links" /></div>
    </template>
  </WallHead>
</template>

<script setup lang="ts">
  /** The top of a page on the wall of the house: the title under the valance. */
  import HeroLinks from '~/components/theatre/HeroLinks.vue'
  import WallHead from '~/components/theatre/WallHead.vue'
  import type { WallHeroBlock } from '~~/types/theatre'
  import { markMarkup, markText } from '~/utils/marks'

  const props = defineProps<{ block: WallHeroBlock }>()

  const p = computed(() => props.block.properties ?? {})
  const lede = computed(() => markMarkup(p.value.lede?.markup))
</script>
