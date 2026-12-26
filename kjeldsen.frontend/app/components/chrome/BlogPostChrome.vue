<template>
  <ReadingProgress />

  <PageHero :hero="hero"><PostBy v-if="pictured" :author="author" :date="date" :minutes="minutes" /></PageHero>

  <div class="sheet on-paper">
    <PostBy v-if="!pictured" :author="author" :date="date" :minutes="minutes" />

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
  import PageHero from '~/components/content/PageHero.vue'
  import PostBy from '~/components/content/PostBy.vue'
  import PostOutline from '~/components/content/PostOutline.vue'
  import CurtainCall from '~/components/theatre/CurtainCall.vue'
  import { escapeHtml, stripMarks } from '~~/shared/text'
  import { readingMinutes } from '~/utils/dates'
  import { gridOf, heroOf, type PageContent } from '~~/types/content'
  import type { HeroBlock } from '~~/types/theatre'

  const props = defineProps<{ content: Extract<PageContent, { contentType: 'blogPostPage' }> }>()

  const grid = computed(() => gridOf(props.content))
  const seo = computed(() => props.content.properties)

  // A post says what it is called, is about and looks like once, for its cards and for its own top. Only one that
  // wants to open some other way has a hero of its own.
  const hero = computed<HeroBlock>(() => {
    const { seoTitle, seoDescription, seoListImage } = seo.value ?? {}
    return (
      heroOf(props.content) ?? {
        contentType: 'pictureHeroBlock',
        id: '',
        properties: {
          title: seoTitle || props.content.name,
          lede: seoDescription ? { markup: `<p>${escapeHtml(seoDescription)}</p>` } : null,
          image: seoListImage ?? null,
        },
      }
    )
  })
  const pictured = computed(() => hero.value.contentType === 'pictureHeroBlock')
  const date = computed(() => seo.value?.seoPublishingDate || null)

  // The writer is picked from the Library; expanded or not, its name is on the item.
  const author = computed(() => {
    const writer = seo.value?.writer?.[0]
    const named = writer?.properties as { writerName?: string | null } | undefined
    return named?.writerName || writer?.name || null
  })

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
