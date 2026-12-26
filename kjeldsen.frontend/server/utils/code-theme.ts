import type { ThemeRegistration } from 'shiki/core'

/**
 * Code in the inks of the site: printed light on the navy of the house (`.code-window` in blocks.css).
 * Few colours, chosen by what a reader scans for: strings gold, keywords sky, names of things that are
 * called rose, comments quiet and italic. Every one is at least 5:1 on the navy.
 */
export const codeTheme: ThemeRegistration = {
  name: 'paper-theatre',
  type: 'dark',
  colors: { 'editor.background': '#1b264f', 'editor.foreground': '#e6ebf7' },
  settings: [
    { settings: { background: '#1b264f', foreground: '#e6ebf7' } },
    { scope: ['comment', 'punctuation.definition.comment'], settings: { foreground: '#99a7d6', fontStyle: 'italic' } },
    { scope: ['string', 'string.quoted', 'string.template', 'markup.inline.raw'], settings: { foreground: '#ecd3a0' } },
    { scope: ['constant.numeric', 'constant.language', 'constant.character', 'constant.other'], settings: { foreground: '#efb5ae' } },
    { scope: ['keyword', 'storage', 'storage.type', 'storage.modifier', 'variable.language'], settings: { foreground: '#9cc6ea' } },
    { scope: ['keyword.operator', 'punctuation', 'meta.brace'], settings: { foreground: '#b9c4e4' } },
    { scope: ['entity.name.function', 'support.function', 'meta.function-call.generic'], settings: { foreground: '#f3c5bf' } },
    { scope: ['entity.name.type', 'entity.name.class', 'support.type', 'support.class', 'entity.name.namespace'], settings: { foreground: '#a5d5cf' } },
    { scope: ['entity.name.tag'], settings: { foreground: '#9cc6ea' } },
    { scope: ['entity.other.attribute-name', 'support.type.property-name', 'variable.other.property', 'meta.object-literal.key'], settings: { foreground: '#d3def3' } },
    { scope: ['markup.heading'], settings: { foreground: '#f3c5bf' } },
    { scope: ['markup.bold'], settings: { fontStyle: 'bold' } },
    { scope: ['markup.italic'], settings: { fontStyle: 'italic' } },
    { scope: ['markup.inserted'], settings: { foreground: '#a5d5cf' } },
    { scope: ['markup.deleted', 'invalid'], settings: { foreground: '#efb5ae' } },
  ],
}
