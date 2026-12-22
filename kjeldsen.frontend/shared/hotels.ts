import manifest from './hotel-manifest.json'

/** One static hotel as its exporter describes it; paths are relative to `/hotel-sites/<slug>/`. */
export interface HotelSite {
  slug: string
  pages: number
  files: number
  bytes: number
  start: string
  danish: string | null
  cactus: string | null
  guest: string | null
}

interface HotelEntry {
  slug: string
  name: string
  /** The AI judges' blind votes on looks. Null for a hotel that was not in the vote. */
  votes: { won: number; of: number } | null
  /** In dollars. Null while it is not known. */
  cost: number | null
  /** Built outside the benchmark: listed by itself. */
  bonus?: boolean
}

export type Hotel = HotelEntry & { site: HotelSite }

const ENTRIES: HotelEntry[] = [
  { slug: 'gpt-6.3-astra', name: 'GPT-6.3 Astra', votes: { won: 24, of: 24 }, cost: 13.71 },
  { slug: 'fable-5.2', name: 'Fable 5.2', votes: { won: 16, of: 17 }, cost: 26.9 },
  { slug: 'kimi-k3.1-pro', name: 'Kimi K3.1 Pro', votes: { won: 23, of: 25 }, cost: 4.53 },
  { slug: 'gpt-6.2-sol', name: 'GPT-6.2 Sol', votes: { won: 11, of: 16 }, cost: 2.63 },
  { slug: 'opus-5.5', name: 'Opus 5.5', votes: { won: 18, of: 25 }, cost: 10.05 },
  { slug: 'sonnet-5.6', name: 'Sonnet 5.6', votes: { won: 18, of: 25 }, cost: 5.13 },
  { slug: 'opus-5.6', name: 'Opus 5.6', votes: { won: 9, of: 16 }, cost: 8.62 },
  { slug: 'gemini-4-neon', name: 'Gemini 4 Neon', votes: { won: 8, of: 17 }, cost: 5.21 },
  { slug: 'gemini-helium', name: 'Gemini Helium', votes: { won: 13, of: 24 }, cost: 2.47 },
  { slug: 'mythos-5.2', name: 'Mythos 5.2', votes: { won: 7, of: 17 }, cost: 22.7 },
  { slug: 'gpt-6-luna', name: 'GPT-6 Luna', votes: { won: 10, of: 26 }, cost: 0.34 },
  { slug: 'deepseek-v4.1-flash', name: 'DeepSeek V4.1 Flash', votes: { won: 6, of: 24 }, cost: 0.2 },
  { slug: 'sonnet-5.5', name: 'Sonnet 5.5', votes: { won: 9, of: 25 }, cost: 4.81 },
  { slug: 'mistral-5-nano', name: 'Mistral 5 Nano', votes: { won: 4, of: 24 }, cost: 0.36 },
  { slug: 'mistral-large-4', name: 'Mistral Large 4', votes: { won: 0, of: 25 }, cost: 4.71 },
  { slug: 'haiku-5.5', name: 'Haiku 5.5', votes: { won: 0, of: 22 }, cost: 2.12 },
  { slug: 'opus-5.6-max', name: 'Opus 5.6, nudged', votes: { won: 19, of: 19 }, cost: 39.89, bonus: true },
]

const sites = new Map((manifest as HotelSite[]).map((site) => [site.slug, site]))

/** The hotels that can be visited: one without files in the manifest is not offered. */
export const HOTELS: Hotel[] = ENTRIES.flatMap((entry) => {
  const site = sites.get(entry.slug)
  return site ? [{ ...entry, site }] : []
})

export const votesText = (hotel: Hotel) => (hotel.votes ? `${hotel.votes.won} of ${hotel.votes.of}` : null)
export const costText = (hotel: Hotel) => (hotel.cost === null ? null : `$${hotel.cost.toFixed(2)}`)
