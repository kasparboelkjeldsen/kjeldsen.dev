/** What the surtitles say, and when, in seconds. The moves that go with them are in play.ts. */
export type Line = { at: number; /** When its still is taken, if not just before the next line. */ still?: number; act?: string; text: string; link?: { text: string; href: string } }

export const REPO = 'https://github.com/kasparboelkjeldsen/kjeldsen.dev'

/** On the desk while the curtain is still down. */
export const BEFORE = 'There is music, if you turn the sound on.'
export const HUSH = 'Shh. It’s starting.'
export const TITLE = 'How a page gets to you'
export const SUBTITLE = 'A play in five very short acts'

/** `at` is also where the act button goes, and, a moment before the next line, where the still picture is taken. */
export const LINES: Line[] = [
  { at: 5.2, still: 9.05, act: 'Act one: The question', text: 'You ask for a page. Somebody has to walk the question over.' },
  { at: 11.4, act: 'Act two: The door', text: 'Cloudflare stands at the door.' },
  { at: 14.2, text: 'Readers in, pests out. That’s it. That’s the job.' },
  { at: 18.6, act: 'Act three: The cloud', text: 'Then comes Azure: two small servers in somebody else’s cloud.' },
  { at: 22.4, still: 24.1, text: 'The cheap ones. It’s a personal site.' },
  { at: 25.4, act: 'Act four: Hovedløst', text: 'Umbraco 19 has all the content and no head. Headless, on purpose.' },
  { at: 30, text: 'So Nuxt 4 is the head.' },
  { at: 33.4, text: 'One brings the words, the other brings the looks. That makes a page.' },
  { at: 39.6, act: 'Act five: The house', text: 'Umbraco Engage sits in the box and does the analytics.' },
  { at: 43.6, text: 'For an experiment, half the house gets this hat.' },
  { at: 46.8, text: 'The other half gets this one.' },
  { at: 50, still: 50.9, text: 'It counts who smiled. The cat abstained.' },
  { at: 53.6, act: 'And then', text: 'All the way back again.' },
  { at: 57.2, still: 59.6, text: 'There it is. It takes a lot longer to tell.' },
  { at: 61, still: 65.1, act: 'Curtain call', text: 'That was everybody. Now for the part theatres don’t show you.' },
  { at: 66.2, still: 69.8, text: 'The back. All of it is on', link: { text: 'GitHub.', href: REPO } },
  { at: 71, text: 'Except the cat.' },
]
/** The curtain falls. */
export const END = 78
