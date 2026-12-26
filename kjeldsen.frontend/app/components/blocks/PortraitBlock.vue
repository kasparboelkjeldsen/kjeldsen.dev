<template>
  <section class="portrait">
    <div v-if="image?.url" class="portrait-figure">
      <div class="portrait-print">
        <img :src="withWidth(image.url, 740)" :srcset="cmsSrcset(image.url, [370, 555, 740, 1110])" sizes="(min-width: 48rem) 23rem, 70vw" :width="image.width ?? undefined" :height="image.height ?? undefined" :alt="alt" loading="lazy" decoding="async">
      </div>
      <i class="portrait-lath" />
    </div>
    <div class="portrait-words">
      <h2 class="display portrait-name" v-html="markText(block.properties?.who)" />
      <ul v-if="labels.length" class="portrait-labels">
        <li v-for="label in labels" :key="label.text" class="on-card" :class="{ 'is-many': label.times }">
          <!-- One sheet for each time, under the one with the words on it. -->
          <i v-for="n in Math.max(0, label.times - 1)" :key="n" class="portrait-sheet" :style="{ '--n': label.times - n }" />
          <span class="portrait-tag" v-html="markText(label.text)" />
          <b v-if="label.times" class="portrait-times">
            <PaperRosette />
            <span><i>×</i>{{ label.times }}</span>
          </b>
        </li>
      </ul>
      <div v-if="markup" class="rte" v-html="markup" />
    </div>
  </section>
</template>

<script setup lang="ts">
  /** Somebody, glued to a lath like the rest of the cast, with a few labels. */
  import type { PortraitBlock } from '~~/types/theatre'
  import PaperRosette from '~/components/theatre/PaperRosette.vue'
  import { markMarkup, markText } from '~/utils/marks'
  import { rowsOf } from '~/utils/rows'
  import { cmsSrcset, withWidth } from '~/utils/images'
  import { stripMarks } from '~~/shared/text'

  const props = defineProps<{ block: PortraitBlock }>()

  const image = computed(() => props.block.properties?.image?.[0] ?? null)
  /** "Umbraco MVP ×2" has been given out twice: a rosette, and one sheet of paper for each. */
  const TIMES = /\s*[×x](\d)$/
  const labels = computed(() =>
    rowsOf(props.block.properties?.labels).map((cells) => {
      const text = cells.join(' ').trim()
      const times = Number(TIMES.exec(text)?.[1] ?? 0)
      return times > 1 ? { text: text.replace(TIMES, ''), times } : { text, times: 0 }
    }),
  )
  const markup = computed(() => markMarkup(props.block.properties?.text?.markup))
  const alt = computed(() => stripMarks(props.block.properties?.who))
</script>
