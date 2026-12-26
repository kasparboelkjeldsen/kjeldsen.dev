<template>
  <div v-if="children.length" class="bills is-wall">
    <!-- The newest post leads. On a listing page the bills come straight under the h1, so their titles
         are second-level headings. -->
    <PostCard v-for="(child, i) in children" :key="child.id" :post="child" :featured="i === 0" heading="h2" />
  </div>

  <p v-else class="text-center text-fg-2">Nothing published here yet.</p>
</template>

<script setup lang="ts">
  import PostCard from './PostCard.vue'

  const props = defineProps<{ path: string }>()

  const { data } = await useChildren(props.path)

  // Already ordered newest-first by the endpoint, which is the only place that knows the rule.
  const children = computed(() => data.value ?? [])
</script>
