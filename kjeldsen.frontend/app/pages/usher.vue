<template>
  <div>
    <WallHead :title="title">
      <template #lede>
        <p class="lede">
          This is a small blog with a very large pair of opera glasses, called Umbraco Engage. Somebody has to hold them.
          Here is everything the usher has written down about you.
        </p>
      </template>
    </WallHead>

    <div class="sheet on-paper py-12 md:py-16">
      <div class="container-prose usher" aria-live="polite" :aria-busy="state === 'waiting'">
        <p v-if="state === 'waiting'" class="usher-aside">The usher is looking for your card.</p>
        <noscript v-html="'<p class=&quot;usher-aside&quot;>Without JavaScript the usher never saw you come in. There is no card.</p>'" />

        <section v-if="state === 'failed'" class="programme on-card">
          <h2 class="display programme-title">The drawer is stuck</h2>
          <p>The usher cannot get at the cards right now.</p>
          <p class="usher-actions"><button type="button" class="btn" @click="look">Try again</button></p>
        </section>

        <section v-else-if="state === 'unknown'" class="programme on-card">
          <h2 class="display programme-title">New face</h2>
          <p>You are not in the drawer yet. The usher writes slowly: a first visit takes about a minute to be filed.</p>
          <p class="usher-actions"><button type="button" class="btn" @click="look">Look again</button></p>
        </section>

        <section v-else-if="state === 'unseen'" class="programme on-card">
          <h2 class="display programme-title">The usher is looking away</h2>
          <p>Nothing you do here is written down, and nobody knows who the earlier pages belong to. It will stay like this for a year, in this browser.</p>
          <p class="usher-actions"><button type="button" class="btn" :disabled="busy" @click="setSeen(true)">You may look again</button></p>
        </section>

        <template v-else-if="dossier">
          <section class="ticket on-card usher-card" aria-label="Your card">
            <div class="ticket-stub"><PaperFigure :name="figure" /></div>
            <div class="ticket-words">
              <h2 class="display">{{ verdict }}</h2>
              <p>{{ first }}</p>
              <p v-if="equipment">{{ equipment }}</p>
              <p v-if="network">{{ network }}</p>
            </div>
          </section>

          <section v-if="dossier.personas.length">
            <h2 class="display usher-title">Who you might be</h2>
            <p class="usher-aside">The usher gives points for what people read and ring. Ten points and a clear lead settle it.</p>
            <dl class="usher-list">
              <div v-for="p in dossier.personas" :key="p.name ?? ''" class="cast-row" :class="{ 'is-you': p.isMatch }">
                <dt>{{ p.name }}</dt>
                <dd><span>{{ points(p.score) }}<template v-if="p.isMatch">, so that is you</template></span></dd>
                <dd class="usher-note">{{ p.description }}</dd>
              </div>
            </dl>
          </section>

          <section v-if="steps.length">
            <h2 class="display usher-title">How far into the evening</h2>
            <ol class="usher-steps">
              <li v-for="s in steps" :key="s.name ?? ''" :class="{ 'is-you': s.isMatch }" :aria-current="s.isMatch ? 'step' : undefined">
                <strong>{{ s.name }}</strong>
                <span>{{ s.isMatch ? 'You are here' : s.score ? points(s.score) : 'Not yet' }}</span>
              </li>
            </ol>
          </section>

          <section v-if="lists.length || dossier.goals.length">
            <h2 class="display usher-title">Lists with your name on</h2>
            <p class="usher-aside">Not your name, strictly. The usher does not know it.</p>
            <ul class="usher-lists">
              <li v-for="s in lists" :key="s.name"><strong>{{ s.name }}.</strong> {{ s.description }}</li>
              <li v-for="g in dossier.goals" :key="g.name"><strong>{{ g.name }}.</strong> {{ g.times === 1 ? 'Once.' : g.times === 2 ? 'Twice.' : `${g.times} times.` }}</li>
            </ul>
          </section>

          <section>
            <h2 class="display usher-title">Your evenings</h2>
            <p v-if="dossier.totalVisits > dossier.visits.length" class="usher-aside">The last {{ dossier.visits.length }} of {{ dossier.totalVisits }}.</p>
            <details v-for="(v, i) in dossier.visits" :key="v.started" class="usher-visit" :open="i === 0">
              <summary>
                <span>{{ day(v.started) }}</span>
                <span class="usher-visit-sum">{{ v.pages.length === 1 ? 'one page' : `${v.pages.length} pages` }}<template v-if="host(v.cameFrom)">, from {{ host(v.cameFrom) }}</template></span>
              </summary>
              <ol>
                <li v-for="(p, n) in v.pages" :key="n">
                  <time :datetime="p.opened">{{ clock(p.opened) }}</time>
                  <div>
                    <strong>{{ pathOf(p.url) }}</strong>
                    <p>{{ behaviour(p) }}</p>
                    <p v-for="(note, k) in p.notes" :key="k" class="usher-note">{{ told(note) }}</p>
                  </div>
                </li>
              </ol>
            </details>
            <p class="usher-aside">The usher is about a minute behind, so this page is not on it yet.</p>
          </section>

          <section class="programme on-card">
            <h2 class="display programme-title">Not on the card</h2>
            <p>
              Your name, your e-mail, or what you do on other sites. Whoever runs this blog can read the same card in the
              backoffice, without knowing whose it is. Here, only this browser can open it.
            </p>
            <p>
              You can have your name taken off. The usher then forgets which card is yours and looks away from now on. The
              card itself stays in the drawer, with nobody attached to it.
            </p>
            <p class="usher-actions">
              <button type="button" class="btn" :disabled="busy" @click="setSeen(false)">Look away</button>
              <button type="button" class="btn" @click="look">Read it again</button>
            </p>
          </section>
        </template>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
  /**
   * What Umbraco Engage knows about the visitor, shown to the visitor.
   *
   * The page is the same for everybody and comes out of the output cache; the card is fetched by the browser, with the
   * visitor's own cookie (server/api/engage/dossier.get.ts). A one-off like /hotels, so it is not in the CMS. The
   * personas, steps and segments and what they are called are: they are Engage's, in the backoffice.
   */
  import PaperFigure from '~/components/theatre/PaperFigure.vue'
  import WallHead from '~/components/theatre/WallHead.vue'
  import type { FigureName } from '~/theatre/figures'
  import { markText } from '~/utils/marks'
  import { canonicalUrl } from '~/utils/seo'
  import type { DossierPage, VisitorDossier } from '~~/types/engage'

  const title = markText("The --usher's-- notebook")

  const state = ref<'waiting' | 'filed' | 'unknown' | 'unseen' | 'failed'>('waiting')
  const dossier = shallowRef<VisitorDossier | null>(null)
  const busy = ref(false)
  const info = useEngageInfo()

  async function look() {
    try {
      const answer = await $fetch('/api/engage/dossier')
      dossier.value = answer.dossier
      state.value = answer.state
    } catch {
      state.value = 'failed'
    }
  }

  async function setSeen(seen: boolean) {
    busy.value = true
    try {
      await $fetch('/api/engage/seen', { method: 'POST', body: { seen } })
      info.value = { ...info.value, pageviewId: null }
      await look()
    } catch {
      state.value = 'failed'
    } finally {
      busy.value = false
    }
  }

  onMounted(look)
  // A new visitor is on the page before Engage has filed them. Ask a few times, then leave it to the button.
  let asked = 0
  let again: ReturnType<typeof setInterval> | undefined
  onMounted(() => {
    again = setInterval(() => {
      if (state.value !== 'unknown' || ++asked > 8) return clearInterval(again)
      if (document.visibilityState === 'visible') void look()
    }, 15_000)
  })
  onBeforeUnmount(() => clearInterval(again))
  // What Engage makes of the visitor changes with this very pageview, once it is registered.
  watch(() => info.value.pageviewId, (id) => id && look())

  // ---------------------------------------------------------------- in words

  // Personas are made up in the backoffice. One this list has never heard of gets a guest.
  const FIGURES: Record<string, FigureName> = { 'The Critic': 'mask', 'The Stagehand': 'robot', "The Cat's Admirer": 'cat' }

  const you = computed(() => dossier.value?.personas.find((p) => p.isMatch))
  const figure = computed<FigureName>(() => FIGURES[you.value?.name ?? ''] ?? 'guest')
  const verdict = computed(() => {
    if (you.value?.name) return `You are ${you.value.name.replace(/^The /, 'the ')}`
    return dossier.value?.personas.some((p) => p.score > 0) ? 'The usher is undecided' : 'Somebody in the dark'
  })

  // Engage comes with a journey of its own. The one shown is the one the visitor has got anywhere on.
  const steps = computed(() => {
    const all = dossier.value?.journeySteps ?? []
    const group = all.find((s) => s.isMatch)?.group ?? all.find((s) => s.score > 0)?.group
    return group ? all.filter((s) => s.group === group) : []
  })
  const lists = computed(() => dossier.value?.segments.filter((s) => s.isMatch) ?? [])

  const latest = computed(() => dossier.value?.visits[0])
  const first = computed(() => {
    const d = dossier.value
    if (!d) return ''
    const since = `First seen ${day(d.firstSeen)} at ${clock(d.firstSeen)}.`
    return d.totalVisits > 1 ? `${since} Back ${d.totalVisits === 2 ? 'once' : `${d.totalVisits - 1} times`} since.` : since
  })
  const equipment = computed(() => {
    const v = latest.value
    return v?.browser ? `Looks through ${v.browser}${v.operatingSystem ? `, on ${v.operatingSystem}` : ''}.` : ''
  })
  const network = computed(() => {
    const v = latest.value
    const ip = v?.pages.at(-1)?.ipAddress
    const from = [v?.city, v?.country].filter(Boolean).join(', ')
    if (!ip) return from ? `Seems to be in ${from}.` : ''
    // Engage drops the end of the address before it is stored.
    const start = ip.replace(/(\.0)+$/, '').replace(/(:0*)+$/, '')
    return `${from ? `Seems to be in ${from}, at` : 'Came in from'} an address that starts with ${start}. The rest was torn off at the door.`
  })

  const points = (n: number) => (n === 1 ? '1 point' : `${n} points`)
  const day = (iso: string) => new Date(iso).toLocaleDateString('en-GB', { day: 'numeric', month: 'long', year: 'numeric' })
  const clock = (iso: string) => new Date(iso).toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit' })

  function pathOf(url: string | null): string {
    try {
      const { pathname } = new URL(url ?? '')
      return pathname === '/' ? 'The front page' : pathname
    } catch {
      return url || 'Somewhere'
    }
  }
  function host(url: string | null): string {
    try {
      const { host } = new URL(url ?? '')
      return host === location.host ? '' : host.replace(/^www\./, '')
    } catch {
      return ''
    }
  }

  function time(seconds: number): string {
    if (seconds < 90) return seconds === 1 ? '1 second' : `${seconds} seconds`
    const minutes = Math.round(seconds / 60)
    return minutes < 90 ? `${minutes} minutes` : `${Math.round(minutes / 60)} hours`
  }
  function behaviour(p: DossierPage): string {
    if (p.secondsOpen === null) return 'Left before the usher found a pencil.'
    const open = `Open for ${time(p.secondsOpen)}`
    const awake = p.secondsActive !== null && p.secondsOpen > 20 && p.secondsActive < p.secondsOpen / 2 ? `, awake for ${time(p.secondsActive)} of it` : ''
    const read = p.scrolledPercent === null ? '' : p.scrolledPercent >= 97 ? '. Got to the bottom' : `. Got ${p.scrolledPercent}% of the way down`
    return `${open}${awake}${read}.`
  }
  function told(note: DossierPage['notes'][number]): string {
    const text = note.text ?? ''
    if (note.kind === 'OutClick') return `Left through ${host(text) || text}.`
    if (note.kind === 'GoalCompletion') return `Goal: ${text.replace(/, [\d.]+$/, '')}.`
    if (note.kind === 'Video') return `Film: ${text}.`
    return `Noted: ${text}.`
  }

  // ---------------------------------------------------------------- head

  const description = 'Everything Umbraco Engage has noted about you on this blog, shown to you and nobody else.'
  const siteUrl = useRuntimeConfig().public.siteUrl

  // Without the CMS there is no navigation, and that render is not for the output cache.
  const event = useRequestEvent()
  const { links } = await useNavigation()
  if (event && !links.value.length) event.context.outputCache = 'bypass'

  useHead({
    title: "The usher's notebook · kjeldsen.dev",
    link: [{ rel: 'canonical', href: canonicalUrl(siteUrl, '/usher') }],
    meta: [{ name: 'description', content: description }],
  })
</script>

<style scoped>
  .usher {
    display: grid;
    gap: 3rem;
  }
  .usher-title {
    margin-bottom: 0.6rem;
    font-size: 1.75rem;
    text-align: center;
  }
  .usher-aside {
    max-width: 34rem;
    margin-inline: auto;
    text-align: center;
    text-wrap: balance;
    font-style: italic;
    color: var(--color-fg-2);
  }
  .usher-card .ticket-words p {
    margin-top: 0.55rem;
  }
  .programme p + p {
    margin-top: 0.9rem;
  }
  .usher-actions {
    display: flex;
    flex-wrap: wrap;
    justify-content: center;
    gap: 0.8rem;
  }
  .programme .usher-actions {
    margin-top: 1.4rem;
  }

  .usher-list {
    margin-top: 1rem;
  }
  .usher-list .cast-row {
    flex-wrap: wrap;
  }
  .usher-list .usher-note {
    display: block;
    flex-basis: 100%;
    margin-top: -0.35rem;
    font-size: 1rem;
  }
  .usher-list .usher-note::before {
    content: none;
  }
  .usher-note {
    color: var(--color-muted);
  }
  .is-you {
    color: var(--color-accent);
  }

  .usher-steps {
    display: grid;
    grid-template-columns: repeat(4, minmax(0, 1fr));
    margin-top: 1.4rem;
    text-align: center;
  }
  .usher-steps li {
    display: grid;
    gap: 0.15rem;
    padding: 1.3rem 0.4rem 0;
    border-top: 2px solid var(--color-line-2);
    position: relative;
  }
  .usher-steps li::before {
    content: '';
    position: absolute;
    top: -0.52rem;
    left: 50%;
    width: 0.95rem;
    height: 0.95rem;
    translate: -50% 0;
    border: 2px solid var(--color-line-2);
    border-radius: 50%;
    background: var(--color-sheet);
  }
  .usher-steps .is-you::before {
    background: #c95f5b;
    border-color: var(--color-fg);
  }
  .usher-steps strong {
    font-family: var(--font-display);
    font-weight: 400;
    font-size: 1.125rem;
  }
  .usher-steps span {
    font-size: 0.9375rem;
    font-style: italic;
  }

  .usher-lists {
    display: grid;
    gap: 0.5rem;
    margin-top: 1rem;
    padding: 0;
    list-style: none;
  }
  .usher-lists strong,
  .usher-visit strong {
    font-family: var(--font-display);
    font-weight: 400;
    font-size: 1.0625em;
    overflow-wrap: anywhere;
  }

  .usher-visit {
    margin-block: 0.4rem;
    border-bottom: 1px solid var(--color-line-2);
  }
  .usher-visit summary {
    display: flex;
    flex-wrap: wrap;
    justify-content: space-between;
    gap: 0 1rem;
    padding-block: 0.7rem;
    font-family: var(--font-display);
    font-size: 1.1875rem;
    cursor: pointer;
  }
  .usher-visit-sum {
    font-family: var(--font-body, inherit);
    font-size: 1rem;
    font-style: italic;
    color: var(--color-fg-2);
  }
  .usher-visit ol {
    display: grid;
    gap: 1rem;
    margin: 0;
    padding: 0.4rem 0 1.4rem;
    list-style: none;
  }
  .usher-visit li {
    display: grid;
    grid-template-columns: 3.4rem minmax(0, 1fr);
    gap: 0.6rem;
  }
  .usher-visit time {
    font-variant-numeric: tabular-nums;
    color: var(--color-muted);
  }
  .usher-visit + .usher-aside {
    margin-top: 1.4rem;
  }

  @media (max-width: 34rem) {
    .usher-steps {
      grid-template-columns: 1fr;
      gap: 0;
      text-align: left;
    }
    .usher-steps li {
      padding: 0 0 1.2rem 1.6rem;
      border-top: 0;
      border-left: 2px solid var(--color-line-2);
      margin-left: 0.5rem;
    }
    .usher-steps li::before {
      top: 0.3rem;
      left: -1px;
    }
  }
</style>
