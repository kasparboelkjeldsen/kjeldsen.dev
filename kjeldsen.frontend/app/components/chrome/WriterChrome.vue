<template>
  <WallHead :title="markText(name)" />
  <section v-if="posts.length" class="container-wide pb-20 md:pb-28">
    <div class="bills">
      <PostCard v-for="post in posts" :key="post.id" :post="post" heading="h2" />
    </div>
  </section>
</template>

<script setup lang="ts">
  /** A writer has a name and no blocks: what they wrote is what there is to say. */
  import PostCard from '~/components/content/PostCard.vue'
  import WallHead from '~/components/theatre/WallHead.vue'
  import { markText } from '~/utils/marks'
  import type { PageContent } from '~~/types/content'

  const props = defineProps<{ content: Extract<PageContent, { contentType: 'writer' }> }>()

  const name = computed(() => props.content.properties?.writerName || props.content.name)

  // Where the blog lives is the editor's call, made in the navigation links.
  const { links } = await useNavigation()
  const { data } = await useChildren(links.value.find((l) => l.destinationType === 'blogPostContainerPage')?.route?.path)
  const posts = computed(() => (data.value ?? []).filter((post) => post.authors.some((author) => author === name.value || author === props.content.name)))
</script>
