import type { VotePair } from '~~/shared/human-vote'
import { isCrossSite } from '../../../utils/auth'
import { asVoteError, brake, forgetResults, humanVote, pollOf } from '../../../utils/human-vote'

/** One choice. Answers with the next pair, so a reader who keeps going waits for one call and not two. */
export default defineEventHandler(async (event) => {
  if (isCrossSite(event)) throw createError({ statusCode: 403, statusMessage: 'Forbidden' })
  const poll = pollOf(event)
  brake(event)

  const body = await readBody<{ ticket?: unknown; choice?: unknown } | null>(event)
  if (typeof body?.ticket !== 'string' || (body.choice !== 'left' && body.choice !== 'right')) {
    throw createError({ statusCode: 400, statusMessage: 'Invalid vote' })
  }

  setResponseHeader(event, 'Cache-Control', 'no-store')
  try {
    const answer = await humanVote<{ counted: boolean; pair: VotePair | null }>(poll, 'vote', { ticket: body.ticket, choice: body.choice })
    forgetResults(poll)
    return answer
  } catch (error) {
    throw asVoteError(error)
  }
})
