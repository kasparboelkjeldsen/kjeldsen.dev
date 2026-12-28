/**
 * What the content route tells the browser about Engage, alongside the page.
 *
 * Enough for the client to attach engagement data to the right pageview, and for debugging which
 * variant was served. Never the visitor id: that stays in an httpOnly cookie.
 */
export interface EngageInfo {
  /** Engage's id for this pageview, when it was registered in time. */
  pageviewId: string | null
  /** The segment alias the page was served for, or null for the default variant. */
  segment: string | null
}

/** Everything Engage has filed about the visitor (kjeldsen.backend/code/engage/Models/VisitorDossier.cs). */
export interface VisitorDossier {
  firstSeen: string
  lastSeen: string | null
  visits: DossierVisit[]
  totalVisits: number
  personas: DossierCandidate[]
  journeySteps: DossierCandidate[]
  segments: Array<{ name: string; description: string | null; isMatch: boolean }>
  goals: Array<{ name: string; times: number }>
}

export interface DossierVisit {
  started: string
  cameFrom: string | null
  browser: string | null
  operatingSystem: string | null
  country: string | null
  city: string | null
  wasPersonalized: boolean
  wasTested: boolean
  pages: DossierPage[]
}

export interface DossierPage {
  opened: string
  url: string | null
  secondsOpen: number | null
  secondsActive: number | null
  scrolledPercent: number | null
  ipAddress: string | null
  wasPersonalized: boolean
  notes: Array<{ kind: 'GoalCompletion' | 'OutClick' | 'Event' | 'Video'; at: string | null; text: string | null }>
}

/** A persona or a step on the customer journey, with the visitor's points for it. */
export interface DossierCandidate {
  group: string | null
  name: string | null
  description: string | null
  color: string | null
  score: number
  isMatch: boolean
}

/** A batch of engagement data for one pageview, sent by the client when the page is left. */
export interface EngageCollectBatch {
  pageviewId: string
  timeOnPage: { totalTimeMillis: number; engagedTimeMillis: number }
  scrollDepth: { pixels: number; percentage: number }
  links: Array<{ href: string; timeClicked: string }>
  /** Engage counts the time of an event in seconds since 1970, and of a link as a date. */
  events: Array<{ category: string; action: string; label: string; timestamp: number }>
}

/** A single custom event, tracked immediately. */
export interface EngageEvent {
  pageviewId: string
  category: string
  action?: string
  label?: string
}
