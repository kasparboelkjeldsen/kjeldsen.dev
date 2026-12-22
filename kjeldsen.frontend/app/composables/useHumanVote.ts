import type { VoteResults } from '~~/shared/human-vote'

/**
 * A Human Vote's ranking. One composable because the vote and the table are two blocks on the same page: they
 * share the data under one key, so a vote cast in one moves the rows in the other.
 *
 * Null when the backend cannot be reached. The article is worth reading without it, so that never fails a render,
 * and a refresh that fails leaves the last answer standing.
 */
export function useHumanVoteResults(poll: string) {
  const key = `human-vote:${poll}`
  const { data: last } = useNuxtData<VoteResults | null>(key)
  return useAsyncData<VoteResults | null>(
    key,
    () => $fetch<VoteResults>(`/api/human-vote/${poll}/results`, { timeout: 6000 }).catch(() => last.value ?? null),
    { default: () => null }
  )
}
