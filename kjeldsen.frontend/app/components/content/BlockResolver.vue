<template>
  <component :is="resolved" v-if="resolved" :block="block" />

  <!-- Unknown block types stay visible rather than disappearing silently. In a headless setup
       an editor can add a doctype before the frontend knows about it, and a blank space is a
       much worse failure than a labelled placeholder. -->
  <div v-else class="border border-dashed p-3 text-sm">
    <strong>{{ block.contentType }}</strong>
    <span class="opacity-60"> — no component</span>
  </div>
</template>

<script setup lang="ts">
  import { defineAsyncComponent } from 'vue'
  import type { AnyBlock } from '~~/types/content'

  const props = withDefaults(defineProps<{ block: AnyBlock; span?: number }>(), { span: 12 })

  // How many of the grid's twelve columns this block occupies. Provided rather than passed, so a
  // block that cares (images size themselves by it) can ask, and the rest never see it.
  provide(BLOCK_SPAN, computed(() => props.span))

  // `contentType` is the union discriminant, so this narrows for free at every call site.
  type BlockType = NonNullable<AnyBlock['contentType']>

  // Async so each block lands in its own chunk instead of the entry bundle. Partial<> because we
  // deliberately do not have a component for every block type — the fallback below covers the rest.
  const blocks: Partial<Record<BlockType, ReturnType<typeof defineAsyncComponent>>> = {
    headerBlock: defineAsyncComponent(() => import('~/components/blocks/HeaderBlock.vue')),
    rteBlock: defineAsyncComponent(() => import('~/components/blocks/RteBlock.vue')),
    codeBlock: defineAsyncComponent(() => import('~/components/blocks/CodeBlock.vue')),
    spotlightBlock: defineAsyncComponent(() => import('~/components/blocks/SpotlightBlock.vue')),
    vimeoBlock: defineAsyncComponent(() => import('~/components/blocks/VimeoBlock.vue')),
    videoBlock: defineAsyncComponent(() => import('~/components/blocks/VideoBlock.vue')),
    imageBlock: defineAsyncComponent(() => import('~/components/blocks/ImageBlock.vue')),
    openImageBlock: defineAsyncComponent(() => import('~/components/blocks/OpenImageBlock.vue')),
    readMoreBlock: defineAsyncComponent(() => import('~/components/blocks/ReadMoreBlock.vue')),
    dataVisioBlock: defineAsyncComponent(() => import('~/components/blocks/DataVisioBlock.vue')),
    tableBlock: defineAsyncComponent(() => import('~/components/blocks/TableBlock.vue')),
    apiUserTest: defineAsyncComponent(() => import('~/components/blocks/ApiUserTest.vue')),
    dangerouslyInlineScriptBlock: defineAsyncComponent(
      () => import('~/components/blocks/DangerouslyInlineScriptBlock.vue')
    ),
    cacheKeyExampleBlock: defineAsyncComponent(
      () => import('~/components/blocks/CacheKeyExampleBlock.vue')
    ),
    canPresentBlock: defineAsyncComponent(() => import('~/components/blocks/CanPresentBlock.vue')),
    photoWallBlock: defineAsyncComponent(() => import('~/components/blocks/PhotoWallBlock.vue')),
    humanVoteBlock: defineAsyncComponent(() => import('~/components/blocks/HumanVoteBlock.vue')),
    humanVoteTableBlock: defineAsyncComponent(() => import('~/components/blocks/HumanVoteTableBlock.vue')),
    actBlock: defineAsyncComponent(() => import('~/components/blocks/ActBlock.vue')),
    lineBlock: defineAsyncComponent(() => import('~/components/blocks/LineBlock.vue')),
    entryBlock: defineAsyncComponent(() => import('~/components/blocks/EntryBlock.vue')),
    programmeBlock: defineAsyncComponent(() => import('~/components/blocks/ProgrammeBlock.vue')),
    castBlock: defineAsyncComponent(() => import('~/components/blocks/CastBlock.vue')),
    figuresBlock: defineAsyncComponent(() => import('~/components/blocks/FiguresBlock.vue')),
    cutOutBlock: defineAsyncComponent(() => import('~/components/blocks/CutOutBlock.vue')),
    asideBlock: defineAsyncComponent(() => import('~/components/blocks/AsideBlock.vue')),
    ticketBlock: defineAsyncComponent(() => import('~/components/blocks/TicketBlock.vue')),
    comparisonBlock: defineAsyncComponent(() => import('~/components/blocks/ComparisonBlock.vue')),
    stageHeroBlock: defineAsyncComponent(() => import('~/components/blocks/StageHeroBlock.vue')),
    wallHeroBlock: defineAsyncComponent(() => import('~/components/blocks/WallHeroBlock.vue')),
    pictureHeroBlock: defineAsyncComponent(() => import('~/components/blocks/PictureHeroBlock.vue')),
    postsBlock: defineAsyncComponent(() => import('~/components/blocks/PostsBlock.vue')),
    portraitBlock: defineAsyncComponent(() => import('~/components/blocks/PortraitBlock.vue')),
  }

  const resolved = computed(() => blocks[props.block.contentType as BlockType] ?? null)
</script>
