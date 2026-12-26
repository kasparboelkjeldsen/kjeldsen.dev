<template>
  <svg viewBox="-30 -30 60 70" aria-hidden="true">
    <path d="M-14 12L-19 36L-10 32L-3 38L1 14ZM14 12L19 36L10 32L3 38L-1 14Z" :fill="tone.tails" stroke="#1b264f" stroke-width="2" stroke-linejoin="round" />
    <path d="M0.0 -27.0L5.0 -21.9L11.7 -24.3L14.0 -17.6L21.1 -16.8L20.3 -9.8L26.3 -6.0L22.5 -0.0L26.3 6.0L20.3 9.8L21.1 16.8L14.0 17.6L11.7 24.3L5.0 21.9L0.0 27.0L-5.0 21.9L-11.7 24.3L-14.0 17.6L-21.1 16.8L-20.3 9.8L-26.3 6.0L-22.5 0.0L-26.3 -6.0L-20.3 -9.8L-21.1 -16.8L-14.0 -17.6L-11.7 -24.3L-5.0 -21.9Z" :fill="tone.rim" stroke="#1b264f" stroke-width="2" stroke-linejoin="round" />
    <path d="M3.8 -16.6L5.0 -21.9M10.6 -13.3L14.0 -17.6M15.3 -7.4L20.3 -9.8M17.0 -0.0L22.5 -0.0M15.3 7.4L20.3 9.8M10.6 13.3L14.0 17.6M3.8 16.6L5.0 21.9M-3.8 16.6L-5.0 21.9M-10.6 13.3L-14.0 17.6M-15.3 7.4L-20.3 9.8M-17.0 0.0L-22.5 0.0M-15.3 -7.4L-20.3 -9.8M-10.6 -13.3L-14.0 -17.6M-3.8 -16.6L-5.0 -21.9" :stroke="tone.pleats" stroke-width="1.6" />
    <circle r="16.5" fill="#fbf9f6" stroke="#1b264f" stroke-width="1.6" />
    <path v-if="star" d="M0 -10.5L3 -3.6L10.4 -3L4.8 1.9L6.5 9.2L0 5.3L-6.5 9.2L-4.8 1.9L-10.4 -3L-3 -3.6Z" fill="#ecd3a0" stroke="#1b264f" stroke-width="1.6" stroke-linejoin="round" />
  </svg>
</template>

<script setup lang="ts">
  /** A rosette of folded paper: gold on coloured paper, blue on gold. With a star, or a middle to write in. */
  const props = defineProps<{ blue?: boolean; star?: boolean }>()

  const tone = computed(() =>
    props.blue ? { rim: '#3544b1', pleats: '#8391b8', tails: '#f8dcd8' } : { rim: '#ecd3a0', pleats: '#bf9459', tails: '#3544b1' },
  )
</script>
