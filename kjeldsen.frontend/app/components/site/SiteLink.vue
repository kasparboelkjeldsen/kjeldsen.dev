<template>
  <NuxtLink v-if="link.route?.path" :to="link.route.path">{{ link.title }}</NuxtLink>
  <!-- Not a page of the site's own router: another site, or a file such as the feed. -->
  <a v-else :href="link.url ?? '/'" :target="link.target ?? undefined" :rel="link.target ? 'noopener' : undefined">{{ link.title }}</a>
</template>

<script setup lang="ts">
  /** A link an editor picked, to a page here or to anywhere else. */
  import type { ApiLinkModel } from '~~/server/delivery-api'

  defineProps<{ link: ApiLinkModel }>()
</script>
