/**
 * The card somebody in front of the stage holds up beside the bell. Whoever it is, only a glove and a sleeve show.
 * Its origin is where the thumb is, on the lower edge of the card. The card can be moved along that edge (theatre.css).
 */
export const SIGN_BOX = '-100 -150 350 470'
const SLEEVE = 'M-30 62C-32 150-42 240-50 330H34C32 240 32 150 30 62Z'
const HAND = 'M-28 58C-40 34-40 6-26-8H26C40 6 38 36 28 58Z'
const CARD = 'M-40-124L214-112L208 8L-46-4Z'
const outline = (d: string) => `<path d="${d}" fill="#fbf9f6" stroke="#fbf9f6" stroke-width="18"/>`
export const SIGN =
  outline(`${SLEEVE}${HAND}M-36 48H36V78H-36Z`) +
  `<path d="${SLEEVE}" fill="#c95f5b" class="o"/><path d="M12 80C14 160 14 240 14 330M-12 80C-14 160-20 240-26 330" stroke="#a84a49" stroke-width="5" fill="none"/>` +
  `<path d="M-36 50H36V78H-36Z" fill="#ecd3a0" class="o"/><path d="${HAND}" fill="#fbf9f6" class="o"/>` +
  `<g class="stage-sign-card">${outline(CARD)}<path d="${CARD}" fill="#fbf9f6" class="o"/><path d="M-31-114L204-103L199-2L-37-13Z" fill="none" stroke="#bf9459" stroke-width="2.6"/>` +
  `<g transform="translate(84-60) rotate(2.7)" fill="#3544b1" text-anchor="middle"><text y="-8">Ring me</text><text y="31">for a show!</text></g></g>` +
  `<path d="M-15 40C-20 24-17 10-10 0C-7-11 10-11 11 2C11 14 13 24 9 38Z" fill="#fbf9f6" class="o"/><path d="M-5 5C-2 1 3 1 5 6" fill="none" class="n"/>`
