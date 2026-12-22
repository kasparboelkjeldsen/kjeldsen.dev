<template>
  <div>
    <PageHero eyebrow="The benchmark, open to visitors" :title="title" size="md">
      <template #lede>
        <p class="rte-lede">
          Every one of these hotels was built by an AI model from the same letter. Pick one and walk around: everything
          is clickable. It is a static copy, so the till and the backoffice are closed.
        </p>
        <p class="mt-4 text-fg-2">
          This page has names on the hotels, which spoils the blind vote.
          <NuxtLink :to="BLOG_POST" class="hotel-link">Read the blog post first</NuxtLink> if you want to vote.
        </p>
      </template>
    </PageHero>

    <section v-if="current" class="hotel-tour" aria-label="The hotels">
      <nav class="hotel-list" aria-label="Pick a hotel">
        <p class="hotel-row hotel-head" aria-hidden="true"><span>Built by</span><span>Votes</span><span>Cost</span></p>
        <!-- Ordinary links, so one works before the script has loaded, and can be copied. -->
        <ul v-for="group in groups" :key="group.label" :aria-label="group.label" :class="{ 'is-bonus': group.bonus }">
          <li v-for="h in group.hotels" :key="h.slug">
            <a :href="`/hotels?hotel=${h.slug}`" class="hotel-row" :aria-current="ready && h.slug === current.slug ? 'true' : undefined" @click="follow($event, h.slug)">
              <span class="hotel-model">{{ h.name }}</span>
              <span v-if="votesText(h)"><span class="sr-only">, votes won: </span>{{ votesText(h) }}</span>
              <span v-else><span class="sr-only">, not in the vote</span></span>
              <span><template v-if="costText(h)"><span class="sr-only">, cost: </span>{{ costText(h) }}</template></span>
            </a>
          </li>
        </ul>
      </nav>

      <HotelBrowser :hotels="HOTELS" :hotel="current" :ready="ready" class="hotel-view" @select="select" />

      <p class="hotel-note">Votes: how often the AI judges picked it as the better looking of two, not knowing who built either. Cost: what the model charged for building it.</p>
      <noscript><p class="hotel-note">Walking around needs JavaScript.</p></noscript>
    </section>
    <p v-else class="container-wide text-fg-2">The hotels are closed at the moment.</p>
  </div>
</template>

<script setup lang="ts">
  /**
   * The websites the models built in the hotel benchmark, to walk around in. A one-off, so it lives here and not in the
   * CMS: the hotels are static files (`public/hotel-sites/`), their names and numbers are in shared/hotels.ts. How they
   * are kept from doing harm is in shared/hotel-sites.ts. See knowledge/hotel-tour.md.
   */
  import HotelBrowser from '~/components/site/HotelBrowser.vue'
  import PageHero from '~/components/site/PageHero.vue'
  import { markText } from '~/utils/marks'
  import { canonicalUrl } from '~/utils/seo'
  import { HOTELS, costText, votesText } from '~~/shared/hotels'

  const BLOG_POST = '/blog/'

  const title = markText('Walk around the --hotels--')

  const groups = [
    { label: 'In the benchmark', bonus: false, hotels: HOTELS.filter((h) => !h.bonus) },
    { label: 'Bonus', bonus: true, hotels: HOTELS.filter((h) => h.bonus) },
  ].filter((g) => g.hotels.length)

  const route = useRoute()

  // Which hotel the address asks for is read in the browser only: the page comes out of a cache that ignores the
  // query (server/utils/cache/output.ts), so the server draws the same page for all of them.
  const slug = ref(HOTELS[0]?.slug)
  const ready = ref(false)
  const current = computed(() => HOTELS.find((h) => h.slug === slug.value))

  function fromAddress(asked: unknown) {
    if (HOTELS.some((h) => h.slug === asked)) slug.value = asked as string
  }
  onMounted(() => {
    fromAddress(route.query.hotel)
    ready.value = true
  })
  watch(() => route.query.hotel, fromAddress)

  /**
   * The address is changed behind the router's back. To the router it would be a navigation, and the Engage plugin
   * ends a pageview at each of those. `current` is where the router keeps the address it returns to.
   */
  function select(to: string) {
    slug.value = to
    const address = `${location.pathname}?hotel=${to}`
    history.replaceState({ ...history.state, current: address }, '', address)
  }

  function follow(event: MouseEvent, to: string) {
    if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return
    event.preventDefault()
    select(to)
  }

  // Two renders are not for the output cache. Nuxt writes the address a page was rendered for into it and, in the
  // browser, goes by that rather than by the address bar: a copy made for one visitor's `?hotel=` would open that
  // hotel for everybody. And unlike the CMS's pages this one renders while the CMS is away, without its navigation.
  const event = useRequestEvent()
  const { links } = await useNavigation()
  if (event && (event.path.includes('?') || !links.value.length)) event.context.outputCache = 'bypass'

  const description = 'Walk around the hotel websites the AI models built from the same letter: what they look like, how the judges voted and what each one cost.'
  const siteUrl = useRuntimeConfig().public.siteUrl

  useHead({
    title: 'Walk around the hotels · kjeldsen.dev',
    link: [{ rel: 'canonical', href: canonicalUrl(siteUrl, '/hotels') }],
  })
  useSeoMeta({
    description,
    ogTitle: 'Walk around the hotels',
    ogDescription: description,
    ogType: 'website',
    twitterCard: 'summary',
  })
</script>

<style scoped>
  .hotel-link {
    color: var(--color-sky);
    text-decoration: underline;
    text-decoration-color: rgb(125 211 252 / 0.35);
    text-underline-offset: 0.25em;
  }
  .hotel-link:hover {
    text-decoration-color: currentColor;
  }

  /* Wider than the rest of the site: a website needs the room. */
  .hotel-tour {
    --hotel-height: calc(100svh - 4.5rem);
    display: grid;
    gap: 1rem;
    max-width: 104rem;
    margin-inline: auto;
    padding-inline: 0.75rem;
  }
  .hotel-view {
    height: var(--hotel-height);
    scroll-margin-top: 0.75rem;
  }
  .hotel-list {
    display: none;
  }
  .hotel-note {
    padding-inline: 0.5rem;
    font-family: var(--font-mono);
    font-size: 0.75rem;
    line-height: 1.6;
    color: var(--color-muted);
  }

  @media (min-width: 64rem) {
    .hotel-tour {
      --hotel-height: clamp(34rem, calc(100svh - 3rem), 68rem);
      grid-template-columns: 19rem minmax(0, 1fr);
      padding-inline: 1.5rem;
    }
    .hotel-list {
      display: block;
      height: var(--hotel-height);
      overflow-y: auto;
      padding-right: 0.25rem;
      scrollbar-width: thin;
      scrollbar-color: var(--color-line-2) transparent;
    }
    .hotel-note {
      grid-column: 2;
    }
  }

  .hotel-row {
    position: relative;
    display: grid;
    grid-template-columns: minmax(0, 1fr) 4.25rem 3.25rem;
    align-items: baseline;
    gap: 0.5rem;
    padding: 0.6rem 0.75rem;
    border-radius: 0.7rem;
    font-family: var(--font-mono);
    font-size: 0.75rem;
    color: var(--color-fg-2);
    white-space: nowrap;
    transition: background-color 0.25s ease;
  }
  .hotel-row > :not(:first-child) {
    text-align: right;
  }
  .hotel-head {
    padding-block: 0.25rem 0.5rem;
    font-size: 0.6875rem;
    color: var(--color-muted);
  }
  .hotel-model {
    font-family: var(--font-sans);
    font-size: 0.9375rem;
    font-weight: 500;
    line-height: 1.3;
    white-space: normal;
    color: var(--color-fg);
  }
  a.hotel-row:hover {
    background: rgb(255 255 255 / 0.05);
  }
  a.hotel-row:focus-visible {
    outline-offset: -2px;
    border-radius: 0.7rem;
  }
  a.hotel-row[aria-current] {
    background: linear-gradient(90deg, rgb(125 211 252 / 0.16), rgb(167 139 250 / 0.1));
  }
  .is-bonus {
    margin-top: 0.6rem;
    padding-top: 0.6rem;
    border-top: 1px solid var(--color-line);
  }
  /* Its name is a sentence and it has no numbers: the name gets the row. */
  .is-bonus .hotel-row {
    grid-template-columns: minmax(0, 1fr) auto auto;
  }
  .is-bonus .hotel-model {
    color: var(--color-ember);
  }
  @media (prefers-reduced-motion: reduce) {
    .hotel-row {
      transition: none;
    }
  }
</style>
