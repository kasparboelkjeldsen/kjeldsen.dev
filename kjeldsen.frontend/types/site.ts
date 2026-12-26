import type { ApiLinkModel } from '~~/server/delivery-api'

/** What is around every page, from the site's root document (server/api/site.get.ts). */
export interface SiteSettings {
  links: ApiLinkModel[]
  footerLinks: ApiLinkModel[]
  footerText: string
}
