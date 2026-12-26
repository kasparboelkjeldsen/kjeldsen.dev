import type { Step } from './recast'

/**
 * How the pages that were written before the paper theatre use its blocks.
 *
 * A step names blocks by their key in Umbraco and says what to make of them; the words always come out of
 * the blocks themselves, so an edit in the backoffice shows here like it always did. See recast.ts for the
 * steps, and knowledge/theatre.md for how a page is turned into the real thing and its recipe thrown away.
 */
export const RECIPES: Record<string, Step[]> = {
  '/': [
    // "The short version", its paragraph and the photo become the portrait. Name and labels are the opening paragraph,
    // which leaves the hero with the second one.
    { make: 'portrait', opening: 'cef247e9-340f-4aa4-ad86-29dfcb0e4239', heading: 'cd6e37e0-2b30-49a6-8a15-86f76249103a', text: 'da530f16-3805-44ab-8621-e1f9a039ab84', image: 'a7d28864-4bb3-4ace-bf64-92d40e95fd42' },
    // The Milky Way: the last of the starry skies.
    { make: 'nothing', of: 'c8592d23-c7c2-4fd5-bc14-43a3ab11e710' },
    { make: 'cutOut', of: '0dffdab3-1140-47de-8352-0773bfa417b0', figure: 'cutout', paper: 'white', span: 4 },
    { make: 'cutOut', of: '25812744-7879-40c3-9d97-69639f746907', figure: 'door', paper: 'rose', span: 4 },
    { make: 'cutOut', of: '80325e90-9114-49ef-9ca7-c33d9d391092', figure: 'bargain', paper: 'gold', span: 4 },
    { make: 'cutOut', of: '6ffc9ee5-0ff5-4f48-af35-856eec188ff7', figure: 'chest', paper: 'sky', span: 4 },
    { make: 'cutOut', of: '5a5993a8-5236-411a-ba55-88d64d51c2f5', figure: 'mask', paper: 'blush', span: 4 },
    { make: 'cutOut', of: '0022ddb6-3a52-409e-9788-3e83f27b9945', figure: 'robot', paper: 'white', span: 4 },
    { make: 'ticket', of: '413cfc37-ae56-43cf-8b28-551561846bec', heading: 'b263b10e-c5cd-4032-a9a3-28b28579ea70', figure: 'mannequin' },
  ],
  '/umbraco-packages/': [
    { make: 'ticket', of: 'fbfd46db-1881-4ef0-ba07-7c71f1c3389f' },
    { make: 'ticket', of: 'ef8e0750-dba9-41bd-97d4-ac95cb73fef5' },
    { make: 'ticket', of: 'fd4fcd0a-5979-4172-8f25-578ea62eaac0' },
  ],
  '/blog/the-grand-umbraco-hotel-or-the-cat-that-declined-to-be-interviewed/': [
    { make: 'epigraph', of: 'd5f6bdba-ae18-4796-b2fb-7203343f3846', before: '97f23a98-4e56-4366-9b97-b7203ba560bb' },
    { make: 'act', of: '29da551e-29ea-4405-bf9a-d592e97d8ed7', figure: 'robot' },
    { make: 'act', of: 'f39e5ca7-4387-4ae9-a547-20e81cb4dfef', figure: 'guest' },
    { make: 'programme', of: '53e58fa7-0006-44b2-9193-ec40bfdf845b' },
    { make: 'act', of: '37306501-bc02-40c6-bcde-709db5185a5f', figure: 'hotel' },
    { make: 'act', of: 'f879f85a-0f1a-4d68-b6e2-dc1674053b64', figure: 'night' },
    { make: 'act', of: '22e3f7ae-3ada-41d5-8d50-bd912eebb296', figure: 'hotelcat' },
  ],
  '/blog/a-win-for-the-little-guys-or-the-little-haiku-that-did/': [
    { make: 'epigraph', of: '40e0df18-0daa-40ed-892e-9bb7695811d2', before: 'a78c6588-4445-4c17-a2a9-6bdeeeb74904' },
    { make: 'programme', of: '04f3115e-63bb-45f9-8dc8-b4b5975638fe' },
    { make: 'aside', of: 'cdbac94f-ef41-4236-891c-4180b47af13b', tone: 'warning' },
  ],
  '/blog/the-umbraco-mcp-benchmark-or-the-little-haiku-that-could/': [
    { make: 'epigraph', of: '0930585e-e904-43b8-be7c-7133c4ef1206', before: '59d87f75-4b99-4899-9fa7-78efcbc18fd3' },
    { make: 'programme', of: '48cca7ce-df81-4c7f-b8a1-241e6d8dfc4c' },
    { make: 'cutOut', of: '17a60b42-81d3-4dbe-9570-49f204b0178a', figure: 'robot', paper: 'gold' },
  ],
  '/blog/can-present-can-present/': [
    { make: 'cutOut', of: 'b1d5861d-5c67-4bdf-bad0-29185275d082', figure: 'theatre', paper: 'gold' },
  ],
  '/blog/securing-and-expanding-the-delivery-api/': [
    { make: 'entry', of: '5773fc56-ddfc-4cd4-990f-1327f6d0f5c6' },
    { make: 'aside', of: 'f7a4513f-2faa-4999-98ca-88529f0f85e8', tone: 'note' },
    { make: 'aside', of: '3bb09d96-4600-4e81-8b0b-3167e9df4700', tone: 'warning' },
    { make: 'aside', of: '3db2f082-d9bf-4fe6-8a41-15e1f34247a2', tone: 'note' },
  ],
  '/blog/cms-and-advanced-caching-in-nuxt/': [
    { make: 'entry', of: '7c73eced-b113-4e50-bb32-696c31662bca' },
    { make: 'aside', of: '40edf8eb-53d5-4dd4-848f-0090972bdba8', tone: 'note' },
  ],
  '/blog/headless-not-hovedloest/': [{ make: 'entry', of: '40a9c614-fb47-4004-93c2-7e566ef49565' }],
  '/blog/the-culture-of-kindness/': [
    { make: 'entry', of: '1f1e9615-8719-430b-8c03-ba96e80a35ff' },
    { make: 'cutOut', of: 'e06823a1-850b-4256-8fc0-c5f9d47521aa', figure: 'mask', paper: 'blush' },
  ],
}

/** The figure on a post's playbill, for posts whose own `poster` field is empty or not there yet. */
export const POSTERS: Record<string, string> = {
  '/blog/can-present-can-present/': 'theatre',
  '/blog/a-win-for-the-little-guys-or-the-little-haiku-that-did/': 'robot',
  '/blog/the-umbraco-mcp-benchmark-or-the-little-haiku-that-could/': 'tower',
  '/blog/securing-and-expanding-the-delivery-api/': 'chest',
  '/blog/cms-and-advanced-caching-in-nuxt/': 'rabbit',
  '/blog/headless-not-hovedloest/': 'mannequin',
  '/blog/the-culture-of-kindness/': 'kindness',
}
