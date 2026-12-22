import { asVoteError, pollOf, voteResults } from '../../../utils/human-vote'

/** The ranking of a Human Vote. Never cached in front of the site: the table that shows it is meant to move. */
export default defineEventHandler(async (event) => {
  const poll = pollOf(event)
  setResponseHeader(event, 'Cache-Control', 'no-store')
  try {
    return await voteResults(poll)
  } catch (error) {
    throw asVoteError(error)
  }
})
