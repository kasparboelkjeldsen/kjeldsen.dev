<template>
  <WallHead :title="title">
    <template v-if="hero.lede" #lede><RteBlock :block="hero.lede" /></template>
  </WallHead>

  <div v-if="hero.rest" class="sheet on-paper flex-1 pt-8 pb-20 md:pt-12 md:pb-28">
    <section class="container-prose">
      <BlockGrid :grid="hero.rest" />
    </section>
  </div>

  <!-- A writer's page has a name and no grid: what they wrote is what there is to say. -->
  <section v-if="posts.length" class="container-wide pb-20 md:pb-28">
    <div class="bills">
      <PostCard v-for="post in posts" :key="post.id" :post="post" heading="h2" />
    </div>
  </section>
</template>

<script setup lang="ts">
  import BlockGrid from '~/components/content/BlockGrid.vue'
  import PostCard from '~/components/content/PostCard.vue'
  import RteBlock from '~/components/blocks/RteBlock.vue'
  import WallHead from '~/components/theatre/WallHead.vue'
  import { markText } from '~/utils/marks'
  import { liftHero } from '~/utils/hero'
  import { gridOf, type PageContent } from '~~/types/content'

  const props = defineProps<{ content: PageContent }>()

  // An opening H1 block is the page's real title; failing that, a writer's name, then the node.
  const hero = computed(() => liftHero(gridOf(props.content)))

  const writer = computed(() => (props.content.properties as { writerName?: string | null } | undefined)?.writerName ?? null)
  const title = computed(() => markText(hero.value.title || writer.value || props.content.name))

  // Where the blog lives is the editor's call, made in the navigation links.
  const isWriter = props.content.contentType === 'writer'
  const { links } = await useNavigation()
  const blogPath = links.value.find((l) => l.destinationType === 'blogPostContainerPage')?.route?.path ?? null
  const { data } = await useChildren(isWriter ? blogPath : null)
  const posts = computed(() => {
    const names = [writer.value, props.content.name]
    return isWriter ? (data.value ?? []).filter((post) => post.authors.some((author) => names.includes(author))) : []
  })
</script>
