<template>
  <section v-if="config" ref="root" class="human-vote on-house breakout" :aria-label="`A blind vote between two ${config.noun}s`">
    <header class="human-vote-head">
      <h2 class="display human-vote-title" v-html="header" />
      <p class="human-vote-text" v-html="text" />
    </header>

    <!-- Voting. Server-rendered as two empty frames: the page comes out of a shared cache, so the pair can only
         be asked for by the browser. -->
    <template v-if="stage === 'voting'">
      <div class="human-vote-bar">
        <div class="human-vote-tabs" role="group" aria-label="Which page of both to look at">
          <button v-for="p in config.pages" :key="p.id" type="button" class="human-vote-tab" :aria-pressed="page === p.id" @click="page = p.id">
            {{ p.label }}
          </button>
        </div>
        <p class="human-vote-count" aria-live="polite">{{ Math.min(picks.length + 1, goal) }} of {{ goal }}</p>
      </div>

      <div class="human-vote-pair" :class="{ 'is-waiting': waiting }">
        <div v-for="side in SIDES" :key="side" class="human-vote-side" :class="{ 'is-picked': picked === side, 'is-passed': picked && picked !== side }">
          <button type="button" class="frame human-vote-pick" :disabled="!pair || waiting" :aria-label="`Pick the ${config.noun} on the ${side}`" @click="vote(side)">
            <img
              v-if="pair"
              :key="`${pair[side]}-${page}`"
              :src="pictureUrl(poll, pair[side], page, 560)"
              :srcset="PICTURE_WIDTHS.map((w) => `${pictureUrl(poll, pair![side], page, w)} ${w}w`).join(', ')"
              sizes="(min-width: 64rem) 25rem, (min-width: 48rem) 45vw, calc(100vw - 5rem)"
              :alt="`${config.noun} on the ${side}, ${pageLabel.toLowerCase()}`"
              class="human-vote-img"
              decoding="async"
            >
            <span class="human-vote-pill" aria-hidden="true">This one</span>
          </button>
          <button v-if="pair" type="button" class="zoom-badge human-vote-zoom" :aria-label="`Look closer at the ${config.noun} on the ${side}`" @click="look(side, $event)">
            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <path d="M15 3h6v6M9 21H3v-6M21 3l-7 7M3 21l7-7" />
            </svg>
          </button>
        </div>
      </div>

      <div class="human-vote-foot">
        <button type="button" class="human-vote-link" :disabled="!pair || waiting" @click="skip">Can't decide, next pair</button>
        <button v-if="picks.length" type="button" class="human-vote-link" :disabled="waiting" @click="finish">Stop here and show me</button>
        <button v-else type="button" class="human-vote-link" @click="stage = 'closed'">No thanks, I'm here to read</button>
      </div>
      <p v-if="problem" class="human-vote-problem" role="alert">
        {{ problem }} <button type="button" class="human-vote-link" @click="load()">Try again</button>
      </p>
      <!-- As markup: a browser with script on reads what is in a noscript as text, and hydration then misses a paragraph. -->
      <noscript v-html="'<p class=&quot;human-vote-problem&quot;>The vote needs JavaScript. The article does not.</p>'" />
    </template>

    <!-- The goal is reached and nothing is given away yet: going on is still a blind vote. -->
    <div v-else-if="stage === 'goal'" ref="goalEl" class="human-vote-goal" tabindex="-1">
      <p>That's {{ picks.length }}, thank you. Once you see who made them, your voting is over.</p>
      <div class="human-vote-foot">
        <button type="button" class="btn btn-primary" @click="finish">Show me who made them</button>
        <button v-if="pair" type="button" class="btn" @click="more">A few more first</button>
      </div>
    </div>

    <div v-else-if="stage === 'done'" ref="doneEl" class="human-vote-done" tabindex="-1">
      <p v-if="agreement" class="human-vote-agree" v-html="agreement" />
      <ol class="human-vote-picks">
        <li v-for="(p, i) in shownPicks" :key="i">
          <img :src="pictureUrl(poll, p.winner, config.pages[0]!.id, 560)" alt="" loading="lazy" decoding="async">
          <span><strong>{{ p.winnerModel }}</strong><small>over {{ p.loserModel }}</small></span>
        </li>
      </ol>
      <p v-if="!results" class="human-vote-problem">Your votes are counted, but the names can't be fetched right now. Try reloading in a minute.</p>
      <a v-if="hasTable" :href="`#human-vote-table-${poll}`" class="human-vote-link">See how everybody voted</a>
    </div>

    <p v-else class="human-vote-foot">
      <button type="button" class="human-vote-link" @click="stage = 'voting'">Changed your mind? Vote after all</button>
    </p>

    <ImageLightbox
      v-if="closer"
      v-model:open="closerOpen"
      :url="closer.url"
      :width="closer.width"
      :height="closer.height"
      :alt="`The ${config.noun} on the ${closer.side}`"
      :caption="`${closer.side === 'left' ? 'Left' : 'Right'}: ${pageLabel}`"
      :return-focus="closer.from"
    />
  </section>

  <div v-else class="frame table-frame table-empty">
    <p>No poll called "{{ poll }}".</p>
  </div>
</template>

<script setup lang="ts">
  /**
   * The Human Vote: two pictures at a time, no names, pick the better one. See knowledge/human-vote.md.
   *
   * Nothing here says which model made what until the reader is done; the pictures go by random ids. When they
   * are, the names come from the results the table block shows too. The ballot and the picks are kept in this
   * browser's localStorage from the first vote on, so a reader who comes back sees their own and cannot vote
   * again after having seen the names.
   */
  import { defineAsyncComponent } from 'vue'
  import type { HumanVoteBlockElementModel } from '~~/server/delivery-api'
  import { DEFAULT_POLL, PICTURE_WIDTHS, POLLS, pictureUrl, type VotePair } from '~~/shared/human-vote'
  import { fetchStatus } from '~/utils/errors'
  import { markText } from '~/utils/marks'

  const ImageLightbox = defineAsyncComponent(() => import('~/components/blocks/ImageLightbox.vue'))

  const props = defineProps<{ block: HumanVoteBlockElementModel }>()

  type Side = 'left' | 'right'
  type Pick = { winner: string; loser: string }
  type Saved = { ballot: string; picks: Pick[]; done: boolean }
  const SIDES: Side[] = ['left', 'right']

  const poll = props.block.properties?.poll?.trim() || DEFAULT_POLL
  const config = POLLS[poll]
  const header = computed(() => markText(props.block.properties?.header?.trim() || `Before you read: which ${config?.noun} is better?`))
  const text = computed(() =>
    markText(props.block.properties?.text?.trim() || 'Two at a time, and no names. Pick the one you would rather show the client.')
  )
  const rounds = Math.min(Math.max(Math.round(props.block.properties?.rounds || 6), 1), 20)

  const root = ref<HTMLElement | null>(null)
  const goalEl = ref<HTMLElement | null>(null)
  const doneEl = ref<HTMLElement | null>(null)
  const stage = ref<'voting' | 'goal' | 'done' | 'closed'>('voting')
  const page = ref(config?.pages[0]?.id ?? '')
  const pageLabel = computed(() => config?.pages.find((p) => p.id === page.value)?.label ?? '')
  const pair = ref<VotePair | null>(null)
  const picks = ref<Pick[]>([])
  const goal = ref(rounds)
  const picked = ref<Side | null>(null)
  const waiting = ref(false)
  const problem = ref('')
  const hasTable = ref(false)
  let ballot: string | null = null

  const { data: results, refresh } = useHumanVoteResults(poll)

  const STORE = `human-vote:${poll}`

  function save() {
    if (!ballot) return
    try {
      localStorage.setItem(STORE, JSON.stringify({ ballot, picks: picks.value, done: stage.value === 'done' } satisfies Saved))
    } catch {
      // Storage is off or full. The vote is counted all the same; it just won't be remembered here.
    }
  }

  function restore() {
    try {
      const saved = JSON.parse(localStorage.getItem(STORE) ?? 'null') as Saved | null
      if (!saved?.ballot || !Array.isArray(saved.picks)) return
      ballot = saved.ballot
      picks.value = saved.picks
      if (saved.done) stage.value = 'done'
      else if (picks.value.length >= goal.value) goal.value = picks.value.length + rounds
    } catch {
      // Not something this block wrote.
    }
  }

  let observer: IntersectionObserver | null = null
  onMounted(() => {
    if (!config) return
    restore()
    hasTable.value = !!document.getElementById(`human-vote-table-${poll}`)
    if (stage.value === 'done') return

    // The first pair is asked for when the block comes near the screen, so a reader who never gets there costs nothing.
    observer = new IntersectionObserver(
      (entries) => {
        if (!entries.some((e) => e.isIntersecting)) return
        observer?.disconnect()
        void load()
      },
      { rootMargin: '400px' }
    )
    if (root.value) observer.observe(root.value)
  })
  onBeforeUnmount(() => observer?.disconnect())

  const wait = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms))

  /** Both pictures in the browser's cache before they are shown, so neither side has a head start. At most two seconds. */
  async function ready(next: VotePair) {
    const width = PICTURE_WIDTHS[(root.value?.clientWidth ?? 0) / 2.2 * devicePixelRatio > PICTURE_WIDTHS[0] ? 1 : 0]
    const pictures = SIDES.map((side) => {
      const img = new Image()
      img.src = pictureUrl(poll, next[side], page.value, width)
      return img.decode().catch(() => {})
    })
    await Promise.race([Promise.all(pictures), wait(2000)])
  }

  function explain(error: unknown) {
    const status = fetchStatus(error as { status?: number; statusCode?: number })
    if (status === 429) return "That's a lot of votes in a short time. Take a break and come back in ten minutes."
    if (status === 400) return 'That pair has been open for too long.'
    return "The vote can't be reached right now."
  }

  async function show(next: VotePair | null) {
    if (!next) {
      // Every pair this ballot may have. Nothing left but the names.
      pair.value = null
      if (picks.value.length) await finish()
      return
    }
    await ready(next)
    ballot = next.ballot
    pair.value = next
  }

  async function load(skipped?: string) {
    waiting.value = true
    problem.value = ''
    try {
      const { pair: next } = await $fetch<{ pair: VotePair | null }>(`/api/human-vote/${poll}/pair`, { method: 'POST', body: { ballot, skip: skipped } })
      await show(next)
    } catch (e) {
      problem.value = explain(e)
    } finally {
      waiting.value = false
    }
  }

  const skip = () => load(pair.value?.ticket)

  const { trackEvent } = useEngage()

  async function vote(side: Side) {
    const current = pair.value
    if (!current || waiting.value) return
    waiting.value = true
    problem.value = ''
    picked.value = side
    try {
      const [answer] = await Promise.all([
        $fetch<{ counted: boolean; pair: VotePair | null }>(`/api/human-vote/${poll}/vote`, { method: 'POST', body: { ticket: current.ticket, choice: side } }),
        wait(420), // long enough to see which one was picked
      ])
      trackEvent('vote', 'cast', poll)
      picks.value.push({ winner: current[side], loser: current[side === 'left' ? 'right' : 'left'] })
      save()
      void refresh()
      if (picks.value.length >= goal.value) {
        // The next pair is kept for a reader who wants more, but its pictures are not fetched yet.
        pair.value = answer.pair
        stage.value = 'goal'
        await nextTick()
        goalEl.value?.focus({ preventScroll: true })
      } else {
        await show(answer.pair)
      }
    } catch (e) {
      problem.value = explain(e)
    } finally {
      picked.value = null
      waiting.value = false
    }
  }

  function more() {
    goal.value = picks.value.length + rounds
    stage.value = 'voting'
  }

  async function finish() {
    stage.value = 'done'
    save()
    await refresh()
    await nextTick()
    doneEl.value?.focus({ preventScroll: true })
  }

  const byId = computed(() => new Map(results.value?.rows.map((r) => [r.id, r]) ?? []))
  const shownPicks = computed(() =>
    picks.value.flatMap((p) => {
      const winner = byId.value.get(p.winner)
      const loser = byId.value.get(p.loser)
      return winner && loser ? [{ winner: p.winner, winnerModel: winner.model, loserModel: loser.model, agreed: (winner.judges.rank ?? 99) < (loser.judges.rank ?? 99) }] : []
    })
  )
  const agreement = computed(() => {
    const all = shownPicks.value.length
    if (!all) return ''
    const agreed = shownPicks.value.filter((p) => p.agreed).length
    if (all === 1) return markText(agreed ? 'The AI judges would have picked the same one.' : 'The AI judges would have picked the other one.')
    return markText(`You and the AI judges agree on **${agreed} of ${all}**.`)
  })

  // The opened picture. Its size is read off the one already on the page: the hotels are not equally tall.
  const closer = ref<{ side: Side; url: string; width: number; height: number; from: HTMLElement } | null>(null)
  const closerOpen = ref(false)
  async function look(side: Side, event: MouseEvent) {
    const from = event.currentTarget as HTMLElement
    const img = from.parentElement?.querySelector('img')
    if (!pair.value || !img?.naturalWidth) return
    const width = PICTURE_WIDTHS[1]
    closer.value = {
      side,
      url: pictureUrl(poll, pair.value[side], page.value, width),
      width,
      height: Math.round((width * img.naturalHeight) / img.naturalWidth),
      from,
    }
    await nextTick()
    closerOpen.value = true
  }
</script>
