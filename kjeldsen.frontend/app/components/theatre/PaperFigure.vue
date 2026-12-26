<template>
  <svg class="paper-art" :class="`is-${name}`" :viewBox="box" :role="label ? 'img' : undefined" :aria-label="label || undefined" :aria-hidden="label ? undefined : 'true'" v-html="art" />
</template>

<script setup lang="ts">
  /**
   * One paper figure from app/theatre/figures.ts. Decoration unless it is given a `label`.
   * With `stick` it is held up on a wooden stick, the way the cast on the big stage is.
   */
  import { FIGURES, type FigureName } from '~/theatre/figures'

  const props = defineProps<{ name: FigureName; label?: string; stick?: boolean }>()

  const uid = useId()
  const STICK = '<path d="M-8-14H8V150H-8Z" fill="#c9a983" class="n"/><path d="M-2 0V150M4 20V150" stroke="#9c7a55" stroke-width="1.5"/>'

  const box = computed(() => (props.stick ? '-150 -330 300 480' : FIGURES[props.name].box))
  const art = computed(() => (props.stick ? STICK : '') + FIGURES[props.name].art.replaceAll('%', `${uid}-`))
</script>
