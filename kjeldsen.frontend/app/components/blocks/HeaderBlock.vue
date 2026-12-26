<template>
  <!-- innerHTML rather than v-html: Vue drops v-html on <component :is>, which renders the heading
       empty. headerTitle is plain text carrying emphasis markers, and markText escapes it before
       turning those into spans, so nothing an editor types can become markup. -->
  <component :is="tag" :id="id || undefined" class="display scroll-mt-24" :class="`heading-${level}`" :innerHTML="title" />
</template>

<script setup lang="ts">
  import type { HeaderBlockElementModel } from '~~/server/delivery-api'
  import { markText } from '~/utils/marks'
  import { slugify } from '~/utils/slug'
  import { headingLevel } from '~~/shared/text'

  const props = defineProps<{ block: HeaderBlockElementModel }>()

  // A package name is one word to the browser: it may break after a dot, before it has to break anywhere.
  const title = computed(() => markText(props.block.properties?.headerTitle).replace(/(\w\.)(?=\w)/g, '$1<wbr>'))

  // A level the datatype does not name falls back to a section heading.
  const level = computed(() => headingLevel(props.block.properties?.headerLevel) ?? 2)

  const tag = computed(() => `h${level.value}`)

  // Second-level headings are the ones a post's outline links to.
  const id = computed(() => (level.value === 2 ? slugify(props.block.properties?.headerTitle) : ''))
</script>
