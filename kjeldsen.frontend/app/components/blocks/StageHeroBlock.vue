<template>
  <div>
    <TheStage v-model:rung="rung" :title="markText(p.title)" :bell="Boolean(p.show)" />

    <div class="apron">
      <div class="apron-lead"><div v-if="lede" class="rte is-bare" v-html="lede" /></div>
      <div v-if="p.links?.length" class="apron-doors"><HeroLinks :links="p.links" /></div>
      <div v-if="note || p.applause" class="apron-note" role="status">
        <template v-if="rung && p.applause">{{ p.applause }}</template>
        <div v-else-if="note" v-html="note" />
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
  /** The top of a page on the big stage: the title on the banner, the words and the buttons on the apron before it. */
  import HeroLinks from '~/components/theatre/HeroLinks.vue'
  import TheStage from '~/components/theatre/TheStage.vue'
  import type { StageHeroBlock } from '~~/types/theatre'
  import { markMarkup, markText } from '~/utils/marks'

  const props = defineProps<{ block: StageHeroBlock }>()

  const p = computed(() => props.block.properties ?? {})
  const lede = computed(() => markMarkup(p.value.lede?.markup))
  const note = computed(() => markMarkup(p.value.note?.markup))

  // Somebody rang the bell on the stage.
  const rung = ref(0)
</script>
