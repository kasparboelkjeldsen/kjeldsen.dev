<template>
  <footer class="site-footer">
    <div class="pt-8">
      <nav aria-label="Footer">
        <NuxtLink v-for="link in links" :key="link.destinationId ?? link.url ?? link.title ?? ''" :to="link.route?.path ?? link.url ?? '/'" class="footlink">
          {{ link.title }}
        </NuxtLink>
        <a href="https://github.com/kasparboelkjeldsen/kjeldsen.dev" class="footlink" rel="noopener" target="_blank">Source on GitHub</a>
        <a href="https://umbraco.com" class="footlink" rel="noopener" target="_blank">Umbraco</a>
        <a href="/feed.xml" class="footlink">RSS</a>
      </nav>
      <p class="site-colophon">
        © {{ year }} Kaspar Boel Kjeldsen. A headless Umbraco experiment: backoffice, frontend, pipelines and
        infrastructure, all open source, run as cheaply as a proper setup allows. Umbraco 19, Nuxt 4, Azure.
      </p>
    </div>
  </footer>
</template>

<script setup lang="ts">
  import type { ApiLinkModel } from '~~/server/delivery-api'

  defineProps<{ links: ApiLinkModel[] }>()

  const year = new Date().getFullYear()
</script>
