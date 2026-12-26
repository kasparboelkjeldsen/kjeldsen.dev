<template>
  <ReadingProgress />

  <SmallStage :image="image" :graphic="graphic" />

  <div class="sheet on-paper">
    <header class="programme-head">
      <h1 class="rise" v-html="title" />
      <p v-if="description" class="lede rise" style="--d: 80ms">{{ description }}</p>
      <p class="programme-by rise" style="--d: 150ms">
        <span v-if="author">By {{ author }}</span>
        <time v-if="date" :datetime="date">{{ formatDate(date) }}</time>
        <span>{{ minutes }} min read</span>
      </p>
    </header>

    <!-- The gaps are a little wider than a block that breaks out of its column, so none runs under the outline. -->
    <div class="container-wide pt-12 md:pt-16 xl:max-w-[92rem]">
      <div class="xl:grid xl:grid-cols-[1fr_44rem_1fr] xl:gap-[5.75rem]">
        <div class="hidden xl:block"></div>

        <article class="container-prose min-w-0 max-xl:px-0 xl:max-w-none xl:px-0">
          <BlockGrid v-if="grid" :grid="grid" />
        </article>

        <aside class="hidden xl:block">
          <PostOutline v-if="grid" :grid="grid" class="sticky top-24" />
        </aside>
      </div>
    </div>

    <CurtainCall>
      <NuxtLink v-if="next" :to="next.path ?? '/'" class="btn">Next: {{ next.label }}</NuxtLink>
      <NuxtLink :to="parentPath" class="btn">All posts</NuxtLink>
    </CurtainCall>
  </div>
</template>

<script setup lang="ts">
  import ReadingProgress from '~/components/site/ReadingProgress.vue'
  import BlockGrid from '~/components/content/BlockGrid.vue'
  import PostOutline from '~/components/content/PostOutline.vue'
  import CurtainCall from '~/components/theatre/CurtainCall.vue'
  import SmallStage from '~/components/theatre/SmallStage.vue'
  import { stripMarks } from '~~/shared/text'
  import { titleHtml } from '~/utils/titles'
  import { formatDate, readingMinutes } from '~/utils/dates'
  import { generatedGraphicOf } from '~/utils/graphics'
  import { gridOf, type PageContent } from '~~/types/content'

  const props = defineProps<{ content: Extract<PageContent, { contentType: 'blogPostPage' }> }>()

  const grid = computed(() => gridOf(props.content))
  const seo = computed(() => props.content.properties)

  const title = computed(() => titleHtml(seo.value?.seoTitle || props.content.name))
  const description = computed(() => seo.value?.seoDescription || null)
  const date = computed(() => seo.value?.seoPublishingDate || null)

  // The writer is a content picker; expanded or not, its name is on the item.
  const author = computed(() => {
    const writer = seo.value?.writer?.[0]
    const named = writer?.properties as { writerName?: string | null } | undefined
    return named?.writerName || writer?.name || null
  })

  // The list image is what the small stage is set with: a photo, or a Generated Graphics item.
  const graphic = computed(() => generatedGraphicOf(seo.value?.seoListImage?.[0]))
  const image = computed(() => (graphic.value ? null : seo.value?.seoListImage?.[0]?.url || null))

  // Reading time from everything the post actually says, whatever kind of block says it.
  const minutes = computed(() => {
    const text = (grid.value?.items ?? [])
      .map((item) => {
        const p = (item.content?.properties ?? {}) as Record<string, unknown>
        return ['headerTitle', 'title', 'header', 'richText', 'text', 'rows']
          .map((key) => p[key])
          .map((v) => (typeof v === 'string' ? v : ((v as { markup?: string } | null)?.markup ?? '')))
          .join(' ')
      })
      .join(' ')
    return readingMinutes(text)
  })

  // The listing this post belongs to: one segment up.
  const parentPath = computed(() => {
    const path = props.content.route?.path ?? '/'
    const parent = path.replace(/\/+$/, '').replace(/[^/]+$/, '')
    return parent || '/'
  })

  // The next post is the one written before this, and after the oldest it is the newest again: every
  // show is still running. The listing is one cached call the blog page makes anyway.
  const { data: siblings } = await useChildren(parentPath.value)
  const next = computed(() => {
    const all = siblings.value ?? []
    const here = all.findIndex((p) => p.id === props.content.id)
    const post = all.length > 1 ? all[(here + 1) % all.length] : undefined
    if (!post) return null
    // Only the title proper: the line under it does not fit on a ticket.
    const label = stripMarks(post.title ?? post.name).split(/\s[-–—]\s|:\s/)[0]
    return { path: post.path, label }
  })
</script>
