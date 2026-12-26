import tailwindcss from '@tailwindcss/vite'
import { HOTEL_SITES, HOTEL_SITE_HEADERS } from './shared/hotel-sites'

// The curtain, drawn aside: inline, so the site has a favicon without a public/ directory.
const favicon =
  'data:image/svg+xml,' +
  encodeURIComponent(
    `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 32 32"><rect width="32" height="32" rx="4" fill="#1b264f"/><path d="M3 5h26v22H3z" fill="#f8dcd8"/><path d="M3 5h13C15 15 11 20 3 23z" fill="#5566b8"/><path d="M29 5H16c1 10 5 15 13 18z" fill="#5566b8"/><path d="M3 27h26v2H3z" fill="#bf9459"/><path d="M3 3h26v4H3z" fill="#bf9459"/></svg>`
  )

export default defineNuxtConfig({
  compatibilityDate: '2026-08-29',
  ssr: true,
  devtools: { enabled: process.env.NODE_ENV !== 'production' },

  css: ['~/assets/css/main.css'],

  // The stylesheet goes into the HTML rather than a render-blocking request of its own: it is
  // about 8 KB compressed, and the page it rides on is served from the output cache anyway.
  features: { inlineStyles: true },

  // Fonts are downloaded at build time and served from this origin under /_fonts/ with hashed
  // names, which Front Door caches at the edge. Nothing is loaded from Google at runtime: the
  // point of the setup is serving fast from cheap Azure, and that point dies if assets go elsewhere.
  modules: ['@nuxt/fonts'],
  fonts: {
    provider: 'google',
    families: [
      { name: 'Gloock', global: true, weights: [400], styles: ['normal'] },
      { name: 'Libre Caslon Text', global: true, weights: [400], styles: ['normal', 'italic'] },
      { name: 'Libre Caslon Text', global: true, weights: [700], styles: ['normal'] },
      { name: 'JetBrains Mono', global: true, weights: [400], styles: ['normal'] },
    ],
    defaults: { subsets: ['latin', 'latin-ext'] },
  },

  nitro: {
    // .br and .gz variants of every build asset, written at build time and served when the
    // client accepts them. Front Door caches the compressed variants too. Dynamic responses are
    // compressed by server/plugins/render.ts and server/utils/compress.ts.
    compressPublicAssets: true,
  },

  // The websites the models built, walked through on /hotels, are somebody else's code on this origin: sandboxed by
  // header, whichever way they are opened. Route rules run before Nitro looks for a file, so the headers are on the
  // files, the compressed variants, the redirects and the 404s alike.
  routeRules: {
    [`${HOTEL_SITES}/**`]: { headers: HOTEL_SITE_HEADERS },
  },

  app: {
    // A short crossfade between routes. The hero on the next page runs its own entrance, so this
    // only has to get the old page out of the way.
    pageTransition: { name: 'page', mode: 'out-in' },
    head: {
      htmlAttrs: { lang: 'en' },
      meta: [
        { name: 'theme-color', content: '#1b264f' },
        { name: 'color-scheme', content: 'light dark' },
      ],
      link: [
        { rel: 'icon', type: 'image/svg+xml', href: favicon },
        { rel: 'alternate', type: 'application/rss+xml', title: 'kjeldsen.dev', href: '/feed.xml' },
      ],
      // Marks the document as scripted before first paint. Entrance effects that hide an element
      // until it scrolls into view are gated on this class, so a browser without JavaScript - or a
      // crawler - gets everything visible and nothing waiting on an observer that never runs.
      // The house lights (components/site/HouseLights.vue) are set here too, so a reader who keeps them
      // down never sees a flash of white paper.
      script: [
        {
          innerHTML:
            "document.documentElement.classList.add('js');try{if(localStorage.getItem('house-lights')==='down')document.documentElement.classList.add('lights-down')}catch(e){}",
          tagPosition: 'head',
        },
      ],
    },
  },

  // Tailwind 4 is a Vite plugin. No tailwind.config.js and no PostCSS config -
  // configuration lives in the CSS file itself via @theme.
  hooks: {
    // The show is for whoever rings the bell. Everybody else should not fetch it ahead of time.
    'build:manifest'(manifest) {
      for (const [file, chunk] of Object.entries(manifest)) if (file.endsWith('TheShow.vue')) chunk.prefetch = false
    },
  },

  vite: {
    plugins: [tailwindcss()],
  },

  runtimeConfig: {
    // Private: server only. The delivery key must never reach the browser, which is
    // why all CMS calls go through the Nitro routes in server/api rather than direct.
    deliveryKey: process.env.DELIVERY_KEY,
    // Umbraco:CMS:Imaging:HMACSecretKey, verbatim. The CMS rejects any image URL carrying
    // processing commands unless it is signed with this, so the media route signs on the way
    // through. Leave it unset and media is proxied unsigned, which is correct for a CMS that
    // has no HMAC key configured.
    imageKey: process.env.IMAGE_HMAC_KEY,
    engage: {
      // Set ENGAGE_ENABLED=false to stop every Engage call: no pageviews, no segments, no cookie.
      // When Engage refuses a host (a 402: the licence does not cover it) the calls back off on
      // their own, see server/utils/engage/client.ts; this is for turning them off outright.
      enabled: process.env.ENGAGE_ENABLED !== 'false',
    },
    public: {
      cmsHost: process.env.CMSHOST || 'https://localhost:44375',
      siteUrl: process.env.SITE_URL || 'http://localhost:3000',
    },
  },
})
