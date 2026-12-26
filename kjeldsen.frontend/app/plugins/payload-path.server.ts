/**
 * Leaves the query string out of the address Nuxt writes into the page.
 *
 * Nuxt puts the full address a page was rendered for in its payload, and in the browser trusts it over the address
 * bar when the two differ. A rendered page is shared through the output cache, so the first visitor's
 * `?utm_source=...` or click id turned up in the address bar of everyone after them, and replaced theirs. Without it
 * the router takes the query from the visitor's own address, which is the only right one.
 */
export default defineNuxtPlugin((nuxtApp) => {
  const path = nuxtApp.payload.path
  if (path) nuxtApp.payload.path = path.split('?')[0]
})
