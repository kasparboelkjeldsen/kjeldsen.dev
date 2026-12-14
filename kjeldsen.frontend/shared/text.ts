/**
 * Small text helpers the server and the app both need, each defined once.
 */

const ESCAPES: Record<string, string> = {
  '&': '&amp;',
  '<': '&lt;',
  '>': '&gt;',
  '"': '&quot;',
  "'": '&#39;',
}

/** Text made safe to put into HTML or XML, as content or inside a quoted attribute. */
export function escapeHtml(value: string): string {
  return value.replace(/[&<>"']/g, (ch) => ESCAPES[ch] ?? ch)
}

/**
 * A title without its `**bold**` and `--italic--` emphasis markers (app/utils/marks.ts), for the
 * places that want plain text: anchor ids, the outline, descriptions, the feed.
 */
export function stripMarks(text: string | null | undefined): string {
  return (text ?? '').replace(/\*\*|--/g, '')
}

/**
 * The level of a header block. `headerLevel` is a string from the datatype ("h2", "2", ...), so
 * the digits are pulled out of it. Null when they do not name a level from 1 to 6.
 */
export function headingLevel(raw: string | null | undefined): number | null {
  const n = parseInt((raw ?? '').replace(/\D/g, ''), 10)
  return n >= 1 && n <= 6 ? n : null
}
