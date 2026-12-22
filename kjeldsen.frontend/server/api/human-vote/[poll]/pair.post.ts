import type { VotePair } from '~~/shared/human-vote'
import { isCrossSite } from '../../../utils/auth'
import { isGuid } from '../../../utils/guid'
import { asVoteError, brake, humanVote, pollOf } from '../../../utils/human-vote'

/** Two sites to choose between. `ballot` is this browser's, once it has one; `skip` is a pair it passed over. */
export default defineEventHandler(async (event) => {
  if (isCrossSite(event)) throw createError({ statusCode: 403, statusMessage: 'Forbidden' })
  const poll = pollOf(event)
  brake(event)

  const body = await readBody<{ ballot?: unknown; skip?: unknown } | null>(event)
  setResponseHeader(event, 'Cache-Control', 'no-store')
  try {
    return await humanVote<{ pair: VotePair | null }>(poll, 'pair', {
      ballot: isGuid(body?.ballot) ? body.ballot : null,
      skip: typeof body?.skip === 'string' ? body.skip : null,
    })
  } catch (error) {
    throw asVoteError(error)
  }
})
