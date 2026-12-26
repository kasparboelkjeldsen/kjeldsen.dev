import { mkdir, readFile, writeFile } from 'node:fs/promises'
import { createHash } from 'node:crypto'
import { join } from 'node:path'

/**
 * Running without the CMS.
 *
 * With `CONTENT_SNAPSHOT=1` the content routes read the JSON under `snapshot/` (made by
 * `node snapshot/fetch.mjs` from what the public site already serves) instead of calling Umbraco,
 * so a design can be worked on without a database, a key or a backoffice. Pictures are fetched
 * from the public site the first time they are asked for and kept in `snapshot/media/`.
 *
 * Off by default: without the variable nothing here is reached.
 */
export const usesSnapshot = () => process.env.CONTENT_SNAPSHOT === '1'

const ROOT = join(process.cwd(), 'snapshot')
const SOURCE = 'https://www.kjeldsen.dev'

const nameOf = (path: string) => (path.replace(/^\/+|\/+$/g, '').replaceAll('/', '__') || 'home') + '.json'

export async function readSnapshot<T>(kind: 'content' | 'children', path: string): Promise<T | null> {
  try {
    return JSON.parse(await readFile(join(ROOT, kind, nameOf(path)), 'utf8')) as T
  } catch {
    return null
  }
}

/** A public media file by its path and query, from disk or, the first time, from the public site. */
export async function readMedia(pathAndQuery: string): Promise<{ body: Buffer; type: string } | null> {
  const id = createHash('sha1').update(pathAndQuery).digest('hex')
  const file = join(ROOT, 'media', id)
  try {
    return { body: await readFile(file), type: await readFile(`${file}.type`, 'utf8') }
  } catch {
    // Not kept yet.
  }
  const response = await fetch(SOURCE + pathAndQuery)
  if (!response.ok) return null
  const body = Buffer.from(await response.arrayBuffer())
  const type = response.headers.get('content-type') ?? 'application/octet-stream'
  await mkdir(join(ROOT, 'media'), { recursive: true })
  await writeFile(file, body)
  await writeFile(`${file}.type`, type)
  return { body, type }
}

/** The Human Vote without its backend: real results as they were, and pairs that count for nothing. */
export async function snapshotVote(poll: string, path: 'results' | 'pair' | 'vote'): Promise<unknown> {
  const results = JSON.parse(await readFile(join(ROOT, `vote-${poll}.json`), 'utf8')) as { rows: { id: string }[] }
  if (path === 'results') return results
  const ids = results.rows.map((row) => row.id).sort(() => Math.random() - 0.5)
  const pair = { ballot: '00000000-0000-4000-8000-000000000000', ticket: `snapshot-${ids[0]}`, left: ids[0], right: ids[1] }
  return path === 'pair' ? { pair } : { counted: false, pair }
}
