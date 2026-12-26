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
            <svg viewBox="-30 -30 60 70" aria-hidden="true">
              <path d="M-14 12L-19 36L-10 32L-3 38L1 14ZM14 12L19 36L10 32L3 38L-1 14Z" fill="#3544b1" stroke="#1b264f" stroke-width="2" stroke-linejoin="round" />
              <path d="M0.0 -27.0L5.0 -21.9L11.7 -24.3L14.0 -17.6L21.1 -16.8L20.3 -9.8L26.3 -6.0L22.5 -0.0L26.3 6.0L20.3 9.8L21.1 16.8L14.0 17.6L11.7 24.3L5.0 21.9L0.0 27.0L-5.0 21.9L-11.7 24.3L-14.0 17.6L-21.1 16.8L-20.3 9.8L-26.3 6.0L-22.5 0.0L-26.3 -6.0L-20.3 -9.8L-21.1 -16.8L-14.0 -17.6L-11.7 -24.3L-5.0 -21.9Z" fill="#ecd3a0" stroke="#1b264f" stroke-width="2" stroke-linejoin="round" />
              <path d="M3.8 -16.6L5.0 -21.9M10.6 -13.3L14.0 -17.6M15.3 -7.4L20.3 -9.8M17.0 -0.0L22.5 -0.0M15.3 7.4L20.3 9.8M10.6 13.3L14.0 17.6M3.8 16.6L5.0 21.9M-3.8 16.6L-5.0 21.9M-10.6 13.3L-14.0 17.6M-15.3 7.4L-20.3 9.8M-17.0 0.0L-22.5 0.0M-15.3 -7.4L-20.3 -9.8M-10.6 -13.3L-14.0 -17.6M-3.8 -16.6L-5.0 -21.9" stroke="#bf9459" stroke-width="1.6" />
              <circle r="16.5" fill="#fbf9f6" stroke="#1b264f" stroke-width="1.6" />
            </svg>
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
