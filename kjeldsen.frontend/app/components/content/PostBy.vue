<template>
  <p class="programme-by rise" style="--d: 150ms">
    <span v-if="author">By {{ author }}</span>
    <time v-if="date" :datetime="date">{{ formatDate(date) }}</time>
    <span>{{ minutes }} min read</span>
  </p>
</template>

<script setup lang="ts">
  import { formatDate } from '~/utils/dates'

  defineProps<{ author: string | null; date: string | null; minutes: number }>()
</script>
