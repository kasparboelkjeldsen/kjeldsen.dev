import { escapeHtml } from '~~/shared/text'
import { markText } from '~/utils/marks'

const EVEN = (text: string, marker: string) => text.split(marker).length % 2 === 1

/**
 * A page title as a title and the line under it: "The Grand Umbraco Hotel - or the cat that declined to be
 * interviewed", "Can-Present: talks on an infinite canvas". Split at the first spaced dash or colon, unless that
 * would cut an emphasis marker in half. The separator stays in the text, for whoever is read to.
 */
export function titleHtml(title: string | null | undefined): string {
  const text = title?.trim() ?? ''
  const cut = /\s[-–—]\s|:\s/.exec(text)
  const main = cut ? text.slice(0, cut.index) : text
  const rest = cut ? text.slice(cut.index + cut[0].length) : ''
  if (!cut || !main || !rest || !EVEN(main, '**') || !EVEN(main, '--')) return `<span class="main">${markText(text)}</span>`
  return `<span class="main">${markText(main)}</span><span class="sr-only">${escapeHtml(cut[0])}</span><span class="subtitle">${markText(rest)}</span>`
}
