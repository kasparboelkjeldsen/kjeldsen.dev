<template>
  <SiteLink v-for="(link, i) in links" :key="i" :link="link" class="btn" :class="{ 'btn-primary': i === 0 }" />
</template>

<script setup lang="ts">
  /** A hero's buttons. The first is the main one. */
  import SiteLink from '~/components/site/SiteLink.vue'
  import type { ApiLinkModel } from '~~/server/delivery-api'

  defineProps<{ links: ApiLinkModel[] }>()
</script>
