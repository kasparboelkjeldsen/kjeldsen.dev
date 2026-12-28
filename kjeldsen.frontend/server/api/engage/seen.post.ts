import { isCrossSite } from '../../utils/auth'
import { lookAgain, lookAway } from '../../utils/engage/visitor'

/** Whether the visitor wants to be written down from now on: `{ "seen": false }` also forgets who they are. */
export default defineEventHandler(async (event) => {
  if (isCrossSite(event)) throw createError({ statusCode: 403, statusMessage: 'Forbidden' })

  const body = await readBody<{ seen?: boolean }>(event)
  if (body?.seen === false) lookAway(event)
  else lookAgain(event)

  setResponseStatus(event, 204)
  return null
})
