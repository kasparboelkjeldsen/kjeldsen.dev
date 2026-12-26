import { getMedia20, type IApiMediaWithCropsResponseModel, type PhotoWallBlockElementPropertiesModel } from '../delivery-api'
import { deliveryClient } from './delivery'
import { usesSnapshot } from './snapshot'
import type { AnyBlock, PhotoWallExtras, WallPhoto } from '~~/types/content'

/**
 * The pictures of a Photo Wall block. The block only holds a folder, and the Delivery API does not say what is
 * in one, so the folder is read here, when the page's payload is made, and the pictures travel with it.
 *
 * One level of folders inside the chosen one is read too, each lending its name to its pictures as their note:
 * a folder per model makes a wall that says who made what.
 */
const MOST = 120

async function childrenOf(id: string): Promise<IApiMediaWithCropsResponseModel[]> {
  const { data, error, response } = await getMedia20({
    client: deliveryClient(),
    query: { fetch: `children:${id}`, sort: ['sortOrder:asc'], take: MOST },
  })
  // A folder that has been deleted since: an empty wall, not a page that fails.
  if (response?.status === 404) return []
  if (error || !data) {
    // Not swallowed: the payload is cached for an hour, and an empty wall would be cached with it.
    console.error(`[photo-wall] ${response?.status} for folder "${id}"`, error)
    throw createError({ statusCode: 502, statusMessage: 'Failed to fetch media' })
  }
  return data.items ?? []
}

const isFolder = (m: IApiMediaWithCropsResponseModel) => m.mediaType === 'Folder'

function photoOf(m: IApiMediaWithCropsResponseModel, note: string): WallPhoto {
  return { url: m.url, width: m.width ?? null, height: m.height ?? null, focal: m.focalPoint ?? null, name: m.name, note }
}

/** Adds `photos` to a photoWallBlock's properties, in place. Other blocks pass through. */
export async function photosForWall<T extends AnyBlock>(block: T): Promise<T> {
  if (block.contentType !== 'photoWallBlock') return block
  const props = block.properties as (PhotoWallBlockElementPropertiesModel & PhotoWallExtras) | undefined
  const folder = props?.folder?.[0]
  if (!props || !folder) return block
  // A snapshot already carries the pictures the folder had.
  if (usesSnapshot()) return block

  const own = props.note?.trim()
  const top = await childrenOf(folder.id)
  const folders = top.filter(isFolder)
  const inside = await Promise.all(folders.map((f) => childrenOf(f.id)))

  // Images only: a drawing or an SVG has nothing to resize, a video nothing to print.
  const images = (list: IApiMediaWithCropsResponseModel[]) => list.filter((m) => m.mediaType === 'Image' && m.url)
  props.photos = [
    ...images(top).map((m) => photoOf(m, own || m.name)),
    ...folders.flatMap((f, i) => images(inside[i]!).map((m) => photoOf(m, own || f.name))),
  ].slice(0, MOST)
  return block
}
