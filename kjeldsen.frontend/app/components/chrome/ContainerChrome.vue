<template>
  <WallHead :title="title" :lede="isWriters ? undefined : 'Every show is still running.'" />

  <section class="container-wide pb-20 md:pb-28">
    <ChildList :path="content.route?.path ?? '/'" />
  </section>
</template>

<script setup lang="ts">
  import ChildList from '~/components/content/ChildList.vue'
  import WallHead from '~/components/theatre/WallHead.vue'
  import { markText } from '~/utils/marks'
  import type { PageContent } from '~~/types/content'

  const props = defineProps<{ content: PageContent }>()

  const isWriters = computed(() => props.content.contentType === 'writerContainerPage')

  // Container names are lower-case in the tree ("blog"); a title wants a capital.
  const title = computed(() => {
    const name = props.content.name ?? ''
    return markText(name.charAt(0).toUpperCase() + name.slice(1))
  })
</script>
