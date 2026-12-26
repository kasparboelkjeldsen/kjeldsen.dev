type Gsap = typeof import('gsap').gsap
type Box = { left: number; right: number; top: number; bottom: number; reach: number }

/** Room around the stage, in its units, so a piece is painted by the time it can be seen. */
const ASIDE = 240
const ABOVE = 24

/**
 * Switches off what nobody can see: pieces waiting under, over or beside the stage, and the side of the set that faces
 * away. Every piece is a layer of its own, and a browser keeps those painted near the screen as well as on it. All of
 * them together were close to a gigabyte on a phone, which then threw layers out and painted them again in every
 * frame: the whole show flickered, controls and all.
 *
 * Like the rest of the play it depends on nothing but where things are now, so winding to any moment works.
 */
export function offstage(gsap: Gsap, root: HTMLElement, half: number) {
  const [front, back] = root.querySelectorAll<HTMLElement>('.show-side')
  // A drawing that is not there cannot be measured.
  for (const side of [front, back]) if (side) side.style.display = ''
  const pieces = [...root.querySelectorAll<HTMLElement>('.show-prop')].map((el) => {
    const nested = Boolean(el.parentElement?.closest('.show-prop'))
    const box: Box = { left: 0, right: 0, top: 0, bottom: 0, reach: 0 }
    if (!nested)
      for (const svg of el.querySelectorAll('svg')) {
        const b = svg.getBBox()
        box.left = Math.min(box.left, b.x)
        box.right = Math.max(box.right, b.x + b.width)
        box.top = Math.min(box.top, b.y)
        box.bottom = Math.max(box.bottom, b.y + b.height)
      }
    box.reach = Math.hypot(Math.max(-box.left, box.right), Math.max(-box.top, box.bottom))
    const num = (target: Element, name: string) => gsap.getProperty(target, name) as number
    const body = el.firstElementChild!
    // Once it is night there is no day behind it.
    const cover = el.dataset.k === 'day' ? root.querySelector('[data-k="night"]') : null
    const hidden = () => {
      if (cover && num(cover, 'opacity') === 1) return true
      const [sx, sy] = [Math.abs(num(el, 'scaleX')), Math.abs(num(el, 'scaleY'))]
      if (!sx || !sy || !num(el, 'opacity')) return true
      if (nested) return false
      const turned = Math.abs(num(el, 'rotation')) > 12 || Math.abs(num(body, 'rotation')) > 12 || num(el, 'scaleX') < 0
      const x = num(el, 'x') + num(body, 'x') * sx
      const y = num(el, 'y') + num(body, 'y') * sy
      const [left, right, top, bottom] = turned ? [-box.reach, box.reach, -box.reach, box.reach] : [box.left, box.right, box.top, box.bottom]
      return x + right * sx < 900 - half - ASIDE || x + left * sx > 900 + half + ASIDE || y + bottom * sy < -ABOVE || y + top * sy > 900 + ABOVE
    }
    return { el, hidden, off: false }
  })
  const turn = root.querySelector('.show-turn')!
  const show = (el: HTMLElement, on: boolean) => {
    const value = on ? '' : 'hidden'
    if (el.style.visibility !== value) el.style.visibility = value
  }

  return () => {
    const angle = gsap.getProperty(turn, 'rotationY') as number
    // Not only hidden but gone: a drawing with a filter in it stays a layer when it is hidden.
    if (front) front.style.display = angle < 90 ? '' : 'none'
    if (back) back.style.display = angle > 0 ? '' : 'none'
    for (const p of pieces) {
      const off = p.hidden()
      if (off === p.off) continue
      p.off = off
      // Hidden on the piece, and left to the parent when it is not: a piece is never more visible than its side.
      show(p.el, !off)
    }
  }
}
