<template>
  <article class="bill on-card" @mouseenter="graphicEl?.replay()">
    <!-- What the poster shows: a paper figure if the post has one, else its list picture. A drawing plays when
         the poster is hovered; on a device without hover it plays once as it scrolls into view. -->
    <div v-if="figure" class="bill-picture is-figure"><PaperFigure :name="figure" /></div>
    <div v-else-if="post.graphic" class="bill-picture">
      <GeneratedGraphic ref="graphicEl" :svg="post.graphic.svg" :script="post.graphic.script" fit="cover" trigger="manual" />
    </div>
    <div v-else-if="post.image" class="bill-picture">
      <img
        :src="withWidth(post.image.url, featured ? 1200 : 800)"
        :srcset="cmsSrcset(post.image.url, featured ? [640, 800, 1000, 1200, 1600] : [320, 400, 480, 560, 640, 720, 800, 1000, 1200])"
        :sizes="featured ? '(min-width: 64rem) 40rem, calc(100vw - 4.7rem)' : '(min-width: 64rem) 20rem, (min-width: 40rem) calc(50vw - 4rem), calc(100vw - 4.7rem)'"
        alt=""
        :width="featured ? 1200 : 800"
        :height="featured ? 750 : 500"
        loading="lazy"
        decoding="async"
      >
    </div>

    <div class="bill-words">
      <p v-if="featured" class="bill-tonight">Tonight</p>
      <component :is="heading" class="bill-title"><NuxtLink :to="post.path ?? '/'" v-html="title" /></component>
      <p v-if="post.description" class="bill-text" :class="featured ? 'line-clamp-6' : 'line-clamp-4'">{{ post.description }}</p>
      <p v-if="post.date || post.authors.length" class="bill-by">
        <time v-if="post.date" :datetime="post.date">{{ formatDate(post.date) }}</time>
        <template v-if="post.date && post.authors.length">, </template>
        <template v-if="post.authors.length">{{ post.authors.join(', ') }}</template>
      </p>
    </div>
  </article>
</template>

<script setup lang="ts">
  /** A post as a playbill: a poster on the wall of the house. */
  import { formatDate } from '~/utils/dates'
  import { cmsSrcset, withWidth } from '~/utils/images'
  import { titleHtml } from '~/utils/titles'
  import GeneratedGraphic from '~/components/blocks/GeneratedGraphic.vue'
  import PaperFigure from '~/components/theatre/PaperFigure.vue'
  import { isFigure } from '~/theatre/figures'
  import type { ChildSummary } from '~~/types/content'

  const props = withDefaults(
    defineProps<{
      post: ChildSummary
      /** The newest on a listing: larger, and on tonight. */
      featured?: boolean
      /** The title's heading level: h2 on a listing page, h3 where the bills hang under a section heading. */
      heading?: 'h2' | 'h3'
    }>(),
    { heading: 'h3' }
  )

  const graphicEl = ref<InstanceType<typeof GeneratedGraphic> | null>(null)
  const title = computed(() => titleHtml(props.post.title ?? props.post.name))
  const figure = computed(() => (isFigure(props.post.poster) ? props.post.poster : null))
</script>
