// Takes a snapshot of what www.kjeldsen.dev already publishes, so the design can be run without
// the CMS, its database or any key. Read-only: plain GETs of public pages, four at a time.
// The browser's own calls are the model: nothing here registers a pageview.
//   node snapshot/fetch.mjs
import { mkdir, writeFile } from 'node:fs/promises'
const SITE = process.env.SNAPSHOT_FROM || 'https://www.kjeldsen.dev'
const here = new URL('.', import.meta.url)
const file = (p) => (p.replace(/^\/+|\/+$/g, '').replaceAll('/', '__') || 'home') + '.json'
const get = async (u) => { const r = await fetch(SITE + u); if (!r.ok) throw new Error(`${r.status} ${u}`); return r.json() }
await mkdir(new URL('content/', here), { recursive: true }); await mkdir(new URL('children/', here), { recursive: true })
const save = (dir, p, d) => writeFile(new URL(`${dir}/${file(p)}`, here), JSON.stringify(d, null, 1))
const seen = new Set(), queue = ['/']
const linksIn = (d) => [...JSON.stringify(d).matchAll(/"path":"(\/[^"?#]*)"/g)].map((m) => m[1]).filter((p) => !p.startsWith('/api/'))
async function take(p) {
  try {
    const d = await get(`/api/content?path=${encodeURIComponent(p)}`); delete d.engage
    await save('content', p, d); let more = linksIn(d)
    if (/Container/.test(d.contentType)) { const c = await get(`/api/content-children?path=${encodeURIComponent(p)}`); await save('children', p, c); more = more.concat(c.map((x) => x.path)) }
    for (const m of more) add(m)
    console.log('ok  ', p, d.contentType)
  } catch (e) { console.log('skip', p, e.message) }
}
function add(p) { p = p.replace(/\/*$/, '/'); if (!seen.has(p)) { seen.add(p); queue.push(p) } }
seen.add('/')
while (queue.length) await Promise.all(queue.splice(0, 4).map(take))
// The navigation and the footer, which are on no page (server/api/site.get.ts).
await save('content', '_site', await get('/api/site'))
