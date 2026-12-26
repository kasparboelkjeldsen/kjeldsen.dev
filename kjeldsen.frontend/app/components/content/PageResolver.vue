<template>
  <div>
    <!-- Most pages are a hero and blocks. A post has a date, an author and an outline besides, and a writer has
         neither hero nor blocks. v-if rather than <component :is> so the discriminated union narrows and each
         gets its own typed content.

         The wrapping element is the single root the route transition animates; the comment sits
         inside it because a root-level comment survives in development and makes a fragment. -->
    <BlogPostChrome v-if="content.contentType === 'blogPostPage'" :content="content" />
    <WriterChrome v-else-if="content.contentType === 'writer'" :content="content" />
    <PageChrome v-else :content="content" />
  </div>
</template>

<script setup lang="ts">
  import BlogPostChrome from '~/components/chrome/BlogPostChrome.vue'
  import PageChrome from '~/components/chrome/PageChrome.vue'
  import WriterChrome from '~/components/chrome/WriterChrome.vue'
  import type { PageContent } from '~~/types/content'

  const props = defineProps<{ content: PageContent }>()

  provide(PAGE_PATH, props.content.route?.path ?? null)
</script>
