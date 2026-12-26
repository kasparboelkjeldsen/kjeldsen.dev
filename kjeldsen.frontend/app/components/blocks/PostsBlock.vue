<template>
  <section class="container-wide" :class="title ? 'py-16 md:py-20' : 'pb-20 md:pb-28'">
    <div v-if="title" class="mb-8 flex flex-wrap items-end justify-between gap-6">
      <h2 class="display text-4xl md:text-5xl" v-html="title" />
      <NuxtLink v-if="p.linkText && path" :to="path" class="footlink">{{ p.linkText }}</NuxtLink>
    </div>

    <div v-if="posts.length" class="bills" :class="{ 'is-wall': p.featured }">
      <!-- Without a title of its own the block follows the page's h1, so the bills are second-level headings. -->
      <PostCard v-for="(post, i) in posts" :key="post.id" :post="post" :featured="Boolean(p.featured) && i === 0" :heading="title ? 'h3' : 'h2'" />
    </div>
    <p v-else class="text-center text-fg-2">Nothing published here yet.</p>
  </section>
</template>

<script setup lang="ts">
  /** The posts under a page, as playbills on the wall. PageBody.vue hangs it there, between two sheets of paper. */
  import PostCard from '~/components/content/PostCard.vue'
  import type { PostsBlock } from '~~/types/theatre'
  import { markText } from '~/utils/marks'

  const props = defineProps<{ block: PostsBlock }>()

  const p = computed(() => props.block.properties ?? {})
  const title = computed(() => markText(p.value.title))

  // Newest first already: the endpoint is the only place that knows the rule.
  const path = p.value.from?.route?.path ?? inject(PAGE_PATH, null)
  const { data } = await useChildren(path)
  const posts = computed(() => (data.value ?? []).slice(0, p.value.count || undefined))
</script>
