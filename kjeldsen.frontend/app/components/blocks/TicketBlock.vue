<template>
  <section class="ticket on-card">
    <div v-if="image || figure" class="ticket-stub" :class="{ 'is-photo': image && !logo }">
      <img v-if="image" :src="withWidth(image.url!, 480)" alt="" :width="image.width ?? undefined" :height="image.height ?? undefined" loading="lazy" decoding="async">
      <PaperFigure v-else-if="figure" :name="figure" />
    </div>
    <div class="ticket-words">
      <h3 class="display" v-html="markText(block.properties?.title)" />
      <p v-if="block.properties?.award" class="ticket-award">
        <PaperRosette blue star />
        <span v-html="markText(block.properties.award)" />
      </p>
      <div v-if="markup" class="rte" v-html="markup" />
      <p v-if="href" class="ticket-link">
        <NuxtLink v-if="inside" :to="href">{{ label }}</NuxtLink>
        <a v-else :href="href" :target="link?.target ?? undefined" rel="noopener">{{ label }}</a>
      </p>
    </div>
  </section>
</template>

<script setup lang="ts">
  /** A ticket to somewhere else, on this site or off it. The whole ticket is the link. */
  import type { TicketBlock } from '~~/types/theatre'
  import PaperFigure from '~/components/theatre/PaperFigure.vue'
  import PaperRosette from '~/components/theatre/PaperRosette.vue'
  import { figureOf } from '~/theatre/figures'
  import { markMarkup, markText } from '~/utils/marks'
  import { withWidth } from '~/utils/images'

  const props = defineProps<{ block: TicketBlock }>()

  const markup = computed(() => markMarkup(props.block.properties?.text?.markup))
  const figure = computed(() => figureOf(props.block.properties?.figure))
  const image = computed(() => props.block.properties?.image?.[0] ?? null)
  // A logo is shown whole on the stub, a photo fills it. A picture that is small or square is taken for a logo.
  const logo = computed(() => {
    const { width, height } = image.value ?? {}
    return !width || !height || width < 700 || Math.abs(width / height - 1) < 0.15
  })

  const link = computed(() => props.block.properties?.link?.[0] ?? null)
  const inside = computed(() => Boolean(link.value?.route?.path) || /^\/(?!\/|api\/)/.test(link.value?.url ?? ''))
  const href = computed(() => link.value?.route?.path ?? link.value?.url ?? null)
  const label = computed(() => props.block.properties?.linkText || link.value?.title || 'Go there')
</script>
