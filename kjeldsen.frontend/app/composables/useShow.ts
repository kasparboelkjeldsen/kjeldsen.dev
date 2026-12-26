/**
 * The show: a short paper play about how this site works (components/theatre/TheShow.vue).
 *
 * Anything can start it: the bell on the big stage, `open()`, or a plain link to `#show` in any page, block or text.
 * ShowHost.vue in the layout catches the links and plays it in a house of its own, on top of the page. So it needs
 * nothing from the page it was started from, and the home page can change without it.
 */
export function useShow() {
  const playing = useState('show', () => false)
  return { playing, open: () => void (playing.value = true), close: () => void (playing.value = false) }
}
