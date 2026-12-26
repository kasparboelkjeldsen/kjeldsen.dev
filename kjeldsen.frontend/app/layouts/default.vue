<template>
  <div class="on-house flex min-h-screen flex-col">
    <SiteHeader :links="links" />

    <main class="flex flex-1 flex-col">
      <slot />
    </main>

    <SiteFooter :links="[...links, ...footerLinks]" :text="footerText" />
    <ShowHost />
  </div>
</template>

<script setup lang="ts">
  import ShowHost from '~/components/theatre/ShowHost.vue'
  import SiteHeader from '~/components/site/SiteHeader.vue'
  import SiteFooter from '~/components/site/SiteFooter.vue'

  const { links, footerLinks, footerText } = await useNavigation()
</script>
