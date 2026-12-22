<template>
  <figure :id="`human-vote-table-${poll}`" ref="root" class="m-0 table-block breakout human-vote-table">
    <div v-if="results" class="frame table-frame">
      <table class="data-table" :aria-label="captionText || 'Ranking by all votes'">
        <thead>
          <tr>
            <th scope="col" class="cell align-right">#</th>
            <th scope="col" class="cell">Model</th>
            <th scope="col" class="cell align-right wide-only">AI judges</th>
            <th scope="col" class="cell align-right wide-only">Readers</th>
            <th scope="col" class="cell align-right">Rating</th>
          </tr>
        </thead>
        <!-- Rows glide to their new place when a vote moves them. -->
        <TransitionGroup tag="tbody" name="vote-row">
          <tr v-for="row in results.rows" :key="row.id">
            <td class="cell align-right is-mono">
              {{ row.rank }}<span v-if="moved(row)" class="vote-moved" :class="moved(row) > 0 ? 'is-up' : 'is-down'" :title="`${Math.abs(moved(row))} ${moved(row) > 0 ? 'up' : 'down'} from the AI judges' ranking`">{{ moved(row) > 0 ? '▲' : '▼' }}<span class="sr-only">{{ Math.abs(moved(row)) }} {{ moved(row) > 0 ? 'up' : 'down' }}</span></span>
            </td>
            <th scope="row" class="cell is-strong">
              {{ row.model }}
              <small class="narrow-only">AI #{{ row.judges.rank }} · readers {{ row.readers?.rank ? `#${row.readers.rank}` : row.readers ? `${row.readers.won} of ${row.readers.met}` : 'not yet' }}</small>
            </th>
            <td class="cell align-right is-mono is-nowrap wide-only">#{{ row.judges.rank }} <span class="vote-won">{{ row.judges.won }} of {{ row.judges.met }}</span></td>
            <td class="cell align-right is-mono is-nowrap wide-only">
              <template v-if="row.readers"><template v-if="row.readers.rank">#{{ row.readers.rank }}</template> <span class="vote-won">{{ row.readers.won }} of {{ row.readers.met }}</span></template>
              <span v-else class="vote-won">not yet</span>
            </td>
            <td class="cell align-right is-mono">{{ row.rating }}</td>
          </tr>
        </TransitionGroup>
      </table>
    </div>
    <div v-else class="frame table-frame table-empty">
      <p class="font-mono text-xs text-muted">The votes can't be counted right now.</p>
    </div>
    <figcaption class="mt-3 text-center font-mono text-xs text-muted">
      <span v-if="captionText" v-html="caption" /><template v-if="captionText && results"> · </template>
      <span v-if="results">{{ tally }}</span>
    </figcaption>
  </figure>
</template>

<script setup lang="ts">
  /**
   * The ranking of a Human Vote: the AI judges' votes and the readers' together, one vote each. Server-rendered,
   * then asked for again when it comes on screen and every few seconds while it stays there. See knowledge/human-vote.md.
   */
  import type { HumanVoteTableBlockElementModel } from '~~/server/delivery-api'
  import { DEFAULT_POLL, type VoteRow } from '~~/shared/human-vote'
  import { markText } from '~/utils/marks'

  const props = defineProps<{ block: HumanVoteTableBlockElementModel }>()

  const EVERY_MS = 8000

  const poll = props.block.properties?.poll?.trim() || DEFAULT_POLL
  const captionText = computed(() => props.block.properties?.caption?.trim() ?? '')
  const caption = computed(() => markText(captionText.value))
  const { data: results, refresh } = useHumanVoteResults(poll)

  /** Places gained (or lost) on the AI judges' own ranking, now that the readers have had their say. */
  const moved = (row: VoteRow) => (row.judges.rank ?? row.rank) - row.rank

  const count = (n: number, one: string, many = `${one}s`) => `${n.toLocaleString('en')} ${n === 1 ? one : many}`
  const tally = computed(() => {
    const r = results.value
    if (!r) return ''
    const readers = r.readerVotes ? `${count(r.readerVotes, 'vote')} from ${count(r.readers, 'reader')}` : 'no reader has voted yet'
    return `${count(r.judgeVotes, 'vote')} from AI judges, ${readers}`
  })

  const root = ref<HTMLElement | null>(null)
  let observer: IntersectionObserver | null = null
  let timer: ReturnType<typeof setInterval> | undefined
  let onScreen = false

  // The page is served from a cache an hour old at worst, so the numbers in it are too: ask at once, then keep asking.
  function follow() {
    clearInterval(timer)
    if (!onScreen || document.hidden) return
    void refresh()
    timer = setInterval(() => void refresh(), EVERY_MS)
  }

  onMounted(() => {
    observer = new IntersectionObserver((entries) => {
      onScreen = entries.at(-1)!.isIntersecting
      follow()
    })
    if (root.value) observer.observe(root.value)
    document.addEventListener('visibilitychange', follow)
  })
  onBeforeUnmount(() => {
    observer?.disconnect()
    clearInterval(timer)
    document.removeEventListener('visibilitychange', follow)
  })
</script>
