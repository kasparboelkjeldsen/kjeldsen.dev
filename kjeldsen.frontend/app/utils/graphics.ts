/**
 * Re-exported from shared/, where the server-side children loader can reach it too.
 *
 * A relative path, not `~~/shared/graphics`: Nuxt scans this folder for auto-imports and follows
 * `export *` itself, without the aliases, so an aliased one fails to resolve at build time.
 */
export * from '../../shared/graphics'
