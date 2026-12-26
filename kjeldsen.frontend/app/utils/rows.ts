/** A text area an editor uses as a small table: a row per line, cells between `|`. Empty lines are nothing. */
export function rowsOf(text: string | null | undefined): string[][] {
  return (text ?? '')
    .split('\n')
    .map((line) => line.split('|').map((cell) => cell.trim()))
    .filter((cells) => cells.some(Boolean))
}
