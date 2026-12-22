/** The Human Vote: what the backend answers with (kjeldsen.backend/code/humanvote), and what each poll shows. */

export interface VotePair {
  ballot: string
  /** Proof that this ballot was given this pair. Sent back with the choice. */
  ticket: string
  left: string
  right: string
}

export interface VoteStanding {
  /** Null while it has been met too few times for a rank to mean anything. */
  rank: number | null
  won: number
  met: number
}

export interface VoteRow {
  id: string
  model: string
  /** Rank and rating are from all votes together, the judges' and the readers'. */
  rank: number
  rating: number
  judges: VoteStanding
  /** Null until a reader has been shown this one. */
  readers: VoteStanding | null
}

export interface VoteResults {
  judgeVotes: number
  readerVotes: number
  readers: number
  rows: VoteRow[]
}

/** The pictures of a poll: public/human-vote/<poll>/<site>-<page>-<width>.webp. */
export interface VotePoll {
  /** One site, in a sentence: "Pick the hotel on the left". */
  noun: string
  pages: { id: string; label: string }[]
}

export const DEFAULT_POLL = 'hotels'

export const POLLS: Record<string, VotePoll> = {
  hotels: {
    noun: 'hotel',
    pages: [
      { id: 'front', label: 'Front page' },
      { id: 'guest', label: 'A guest' },
      { id: 'cactus-wing', label: 'Cactus Wing' },
    ],
  },
}

export const PICTURE_WIDTHS = [560, 1120] as const

export function pictureUrl(poll: string, site: string, page: string, width: (typeof PICTURE_WIDTHS)[number]): string {
  return `/human-vote/${poll}/${site}-${page}-${width}.webp`
}
