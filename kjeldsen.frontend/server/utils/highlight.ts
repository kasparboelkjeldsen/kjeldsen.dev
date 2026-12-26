import { createHighlighterCore, type HighlighterCore, type ThemedToken } from 'shiki/core'
import { createJavaScriptRegexEngine } from 'shiki/engine/javascript'
import { parseFence } from '~~/shared/fence'
import { escapeHtml } from '~~/shared/text'
import { codeTheme } from './code-theme'
import { photosForWall } from './photo-wall'
import { stillForVisio } from './visio'
import { gridOf, type AnyBlock, type BlockGrid, type CodeBlockExtras, type PageContent } from '~~/types/content'

/**
 * Syntax highlighting, server side only.
 *
 * Code blocks are highlighted once, when the delivery payload is fetched, and the result travels
 * to the browser as ready-made spans. Nothing of shiki reaches the client bundle, and a cached
 * payload carries its highlighting with it.
 *
 * V1 shipped shiki with its WebAssembly regex engine and had to inline a dozen of its ESM
 * dependencies into the Nitro build to make that work. This uses the fine-grained core with the
 * pure JavaScript engine and only the grammars the site's posts use, loaded on first use.
 */
const THEME = 'paper-theatre'

// Grammars by fence name, loaded lazily. The alias map covers what editors actually type.
// Through shiki's own subpaths (`shiki/langs/*.mjs`), not `@shikijs/langs` directly: that is shiki's
// dependency, not this project's. The theme is the site's own, in code-theme.ts.
const GRAMMARS: Record<string, () => Promise<unknown>> = {
  csharp: () => import('shiki/langs/csharp.mjs'),
  json: () => import('shiki/langs/json.mjs'),
  html: () => import('shiki/langs/html.mjs'),
  typescript: () => import('shiki/langs/typescript.mjs'),
  javascript: () => import('shiki/langs/javascript.mjs'),
  bash: () => import('shiki/langs/bash.mjs'),
  yaml: () => import('shiki/langs/yaml.mjs'),
  xml: () => import('shiki/langs/xml.mjs'),
  css: () => import('shiki/langs/css.mjs'),
  vue: () => import('shiki/langs/vue.mjs'),
  powershell: () => import('shiki/langs/powershell.mjs'),
  razor: () => import('shiki/langs/razor.mjs'),
  markdown: () => import('shiki/langs/markdown.mjs'),
}

const ALIASES: Record<string, string> = {
  cs: 'csharp',
  'c#': 'csharp',
  ts: 'typescript',
  js: 'javascript',
  sh: 'bash',
  shell: 'bash',
  zsh: 'bash',
  yml: 'yaml',
  ps: 'powershell',
  ps1: 'powershell',
  pwsh: 'powershell',
  md: 'markdown',
  cshtml: 'razor',
  jsonc: 'json',
}

let core: Promise<HighlighterCore> | null = null
const loaded = new Set<string>()

function highlighter(): Promise<HighlighterCore> {
  core ??= createHighlighterCore({
    themes: [codeTheme],
    langs: [],
    engine: createJavaScriptRegexEngine({ forgiving: true }),
  })
  return core
}

/** The grammar name for a fence label, or null when there is no grammar for it. */
export function grammarFor(lang: string): string | null {
  const name = ALIASES[lang] ?? lang
  return name in GRAMMARS ? name : null
}

async function ensureGrammar(h: HighlighterCore, name: string): Promise<void> {
  if (loaded.has(name)) return
  await h.loadLanguage(await (GRAMMARS[name] as () => Promise<never>)())
  loaded.add(name)
}

function tokenHtml(token: ThemedToken): string {
  const styles: string[] = []
  if (token.color) styles.push(`color:${token.color}`)
  if (token.fontStyle && token.fontStyle & 1) styles.push('font-style:italic')
  if (token.fontStyle && token.fontStyle & 2) styles.push('font-weight:600')
  const text = escapeHtml(token.content)
  return styles.length ? `<span style="${styles.join(';')}">${text}</span>` : text
}

/**
 * Highlights one code field. Returns one HTML string per line, or null when the language has no
 * grammar here - the component then renders the text plain.
 */
export async function highlightCode(raw: string | null | undefined): Promise<{ lines: string[]; lang: string } | null> {
  const { lang, body } = parseFence(raw)
  const name = grammarFor(lang)
  if (!name || !body) return null

  try {
    const h = await highlighter()
    await ensureGrammar(h, name)
    const tokens = h.codeToTokensBase(body, { lang: name, theme: THEME })
    return { lines: tokens.map((line) => line.map(tokenHtml).join('')), lang }
  } catch (e) {
    console.warn(`[highlight] ${lang} failed`, e)
    return null
  }
}

/** Adds `highlighted` and `language` to a code block's properties, in place. Other blocks pass through. */
export async function highlightBlock<T extends AnyBlock>(block: T): Promise<T> {
  if (block.contentType !== 'codeBlock') return block
  const props = block.properties as ({ code?: string | null } & CodeBlockExtras) | undefined
  const result = await highlightCode(props?.code)
  if (result && props) {
    props.highlighted = result.lines
    props.language = result.lang
  }
  return block
}

/**
 * Everything a block gets done to it on the server before the payload is cached: code blocks are
 * highlighted, Data Visio blocks get a still of their chart, Photo Walls their pictures. The span is the grid columns the
 * block occupies, which decides how wide the still is drawn.
 */
export async function prepareBlock<T extends AnyBlock>(block: T, span = 12): Promise<T> {
  await highlightBlock(block)
  stillForVisio(block, span)
  await photosForWall(block)
  return block
}

async function prepareGrid(grid: BlockGrid | null | undefined): Promise<void> {
  for (const item of grid?.items ?? []) {
    if (item.content) await prepareBlock(item.content, item.columnSpan || 12)
    for (const area of item.areas ?? []) {
      for (const areaItem of area.items ?? []) {
        if (areaItem.content) await prepareBlock(areaItem.content, 12)
      }
    }
  }
}

/** Prepares every block in a page's grid (highlighting, chart stills), in place, and returns the page. */
export async function prepareContent<T extends PageContent>(content: T): Promise<T> {
  await prepareGrid(gridOf(content))
  return content
}
