<template>
  <TheStage v-model:rung="rung" :title="title" />

  <div class="apron">
    <div class="apron-lead"><RteBlock v-if="hero.lede" :block="hero.lede" class="is-bare" /></div>
    <div class="apron-doors">
      <NuxtLink v-if="blogPath" :to="blogPath" class="btn btn-primary">Read the blog</NuxtLink>
      <a href="https://github.com/kasparboelkjeldsen/kjeldsen.dev" class="btn" rel="noopener" target="_blank">Source on GitHub</a>
    </div>
    <p class="apron-note" role="status">
      <template v-if="!rung">
        The bell on the stage works. Ring it, and <a href="#show" class="footlink">the cast puts on a play</a> about how this site is made. It takes a bit over a minute.
      </template>
      <template v-else>That was the play. Everyone bowed. The cat was on the stage, which is not the same thing.</template>
    </p>
  </div>

  <div v-if="hero.rest" class="sheet on-paper pb-20 md:pb-28">
    <div class="cut-line" aria-hidden="true"><PaperFigure name="scissors" /></div>
    <section class="container-wide">
      <BlockGrid :grid="hero.rest" wide />
    </section>
  </div>

  <section v-if="posts.length" class="container-wide py-16 md:py-20">
    <div class="mb-8 flex flex-wrap items-end justify-between gap-6">
      <h2 class="display text-4xl md:text-5xl">From the blog</h2>
      <NuxtLink v-if="blogPath" :to="blogPath" class="footlink">All posts</NuxtLink>
    </div>
    <div class="bills">
      <PostCard v-for="post in posts" :key="post.id" :post="post" />
    </div>
  </section>
</template>

<script setup lang="ts">
  import BlockGrid from '~/components/content/BlockGrid.vue'
  import PostCard from '~/components/content/PostCard.vue'
  import RteBlock from '~/components/blocks/RteBlock.vue'
  import PaperFigure from '~/components/theatre/PaperFigure.vue'
  import TheStage from '~/components/theatre/TheStage.vue'
  import { markText } from '~/utils/marks'
  import { liftHero } from '~/utils/hero'
  import { gridOf, type PageContent } from '~~/types/content'

  const props = defineProps<{ content: Extract<PageContent, { contentType: 'homePage' }> }>()

  // The stage and the apron carry the page's own opening blocks: the H1 hangs on the banner, the
  // first paragraph after it stands on the apron. See utils/hero.ts.
  const hero = computed(() => liftHero(gridOf(props.content)))
  const title = computed(() => markText(hero.value.title || props.content.name || 'kjeldsen.dev'))

  // Somebody rang the bell on the stage.
  const rung = ref(0)

  // Where the blog lives is the editor's call, made in the navigation links.
  const blogPath = computed(
    () =>
      props.content.properties?.links?.find((l) => l.destinationType === 'blogPostContainerPage')?.route
        ?.path ?? null
  )

  const { data } = await useChildren(blogPath.value)

  const posts = computed(() => (data.value ?? []).slice(0, 3))
</script>
