<template>
  <footer class="site-footer">
    <div class="pt-8">
      <nav aria-label="Footer">
        <SiteLink v-for="link in links" :key="link.destinationId ?? link.url ?? link.title ?? ''" :link="link" class="footlink" />
      </nav>
      <p v-if="text" class="site-colophon">© {{ year }} {{ text }}</p>
    </div>
  </footer>
</template>

<script setup lang="ts">
  /** What it says and links to is on the home page's Site tab in Umbraco. */
  import SiteLink from '~/components/site/SiteLink.vue'
  import type { ApiLinkModel } from '~~/server/delivery-api'

  defineProps<{ links: ApiLinkModel[]; text: string }>()

  const year = new Date().getFullYear()
</script>
