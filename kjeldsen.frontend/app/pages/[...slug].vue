<template>
  <div>
    <!-- One unconditional root element, and nothing beside it - not even a comment, which Vue
         keeps in development and which would make this a fragment again. The route transition
         can only animate a single element, and a page whose root is a v-if or a fragment leaves
         nothing to mount on client-side navigation. -->
    <PageResolver v-if="data" :content="data" />
  </div>
</template>

<script setup lang="ts">
  import PageResolver from '~/components/content/PageResolver.vue'
  import { canonicalUrl, describe } from '~/utils/seo'
  import { stripMarks } from '~~/shared/text'
  import { fetchStatus } from '~/utils/errors'
  import { CARD_SIZE, generatedGraphicOf, graphicCardUrl } from '~/utils/graphics'
  import type { SeoCompositionContentPropertiesModel } from '~~/server/delivery-api'

  const route = useRoute()
  const path = toContentPath(route.params.slug as string | string[])
  const { data, error } = await useContentByPath(path)

  // A missing page has to answer 404, not 200 with "not found" in the body - otherwise crawlers
  // and the CDN treat every typo'd URL as real content. Anything else that went wrong fetching it
  // is the CMS's trouble, not the address's: 502. `fatal` renders the error page.
  if (error.value || !data.value) {
    const notFound = !error.value || fetchStatus(error.value) === 404
    throw createError({
      statusCode: notFound ? 404 : 502,
      statusMessage: notFound ? 'Page not found' : 'The page could not be fetched',
      fatal: true,
    })
  }

  const config = useRuntimeConfig()
  const siteUrl = config.public.siteUrl.replace(/\/$/, '')

  // Every page an editor makes has the SEO composition; a writer has not.
  const seo = computed(() => data.value?.properties as Partial<SeoCompositionContentPropertiesModel> | undefined)

  const isHome = computed(() => data.value?.contentType === 'homePage')
  const pageTitle = computed(() => stripMarks(seo.value?.seoTitle || data.value?.name || 'kjeldsen.dev'))

  // The page's own route as the CMS reports it, so `/blog` and `/blog/?x=1` both name `/blog/`.
  const canonical = computed(() => canonicalUrl(siteUrl, data.value?.route?.path ?? route.path))

  useHead({
    title: () => (isHome.value ? pageTitle.value : `${pageTitle.value} · kjeldsen.dev`),
    link: [{ rel: 'canonical', href: canonical }],
  })

  const description = computed(() => seo.value?.seoDescription || describe(data.value))

  const ogMedia = computed(() => seo.value?.seoListImage?.[0])
  const ogGraphic = computed(() => generatedGraphicOf(ogMedia.value))

  useSeoMeta({
    description: () => description.value,
    ogTitle: () => pageTitle.value,
    ogDescription: () => description.value,
    ogType: () => (data.value?.contentType === 'blogPostPage' ? 'article' : 'website'),
    // A Generated Graphics item goes out as a JPEG card the CMS rasterises from the drawing
    // (/api/media/card/<key>.jpg), because crawlers want an image URL and hardly any of them
    // render SVG. Its size is known, so it is declared.
    ogImage: () => {
      const url = ogMedia.value?.url
      const path = ogGraphic.value ? graphicCardUrl(ogGraphic.value) : url ? `${url}${url.includes('?') ? '&' : '?'}width=1200` : null
      return path ? `${siteUrl}${path}` : undefined
    },
    ogImageWidth: () => (ogGraphic.value ? CARD_SIZE.width : undefined),
    ogImageHeight: () => (ogGraphic.value ? CARD_SIZE.height : undefined),
    ogImageType: () => (ogGraphic.value ? 'image/jpeg' : undefined),
    twitterCard: 'summary_large_image',
  })
</script>
