<template>
  <!-- Not class="outline": that is a Tailwind utility and draws a box around the nav. -->
  <nav v-if="headings.length > 1" aria-label="On this page" class="post-outline">
    <p>On this page</p>
    <ol class="mt-3 flex flex-col">
      <li v-for="h in headings" :key="h.id">
        <a :href="`#${h.id}`" class="outline-link" :class="{ 'is-active': h.id === active }">
          {{ h.text }}
        </a>
      </li>
    </ol>
  </nav>
</template>

<script setup lang="ts">
  /**
   * The post's acts and second-level headings, with the one currently under the reader lit.
   *
   * Ids come from the same slugify the heading block uses, so the two agree without either knowing
   * about the other. Only rendered when there is something to navigate.
   */
  import { slugify } from '~/utils/slug'
  import { headingLevel, stripMarks } from '~~/shared/text'
  import type { BlockGrid } from '~~/types/content'

  const props = defineProps<{ grid: BlockGrid }>()

  const headings = computed(() =>
    props.grid.items
      .map((item) => item.content)
      .filter((c) => c?.contentType === 'headerBlock' || c?.contentType === 'actBlock')
      .map((c) => {
        if (c.contentType === 'actBlock') {
          return { level: 2, text: stripMarks(c.properties?.title), id: slugify(c.properties?.title) }
        }
        const p = c.properties as { headerTitle?: string | null; headerLevel?: string | null } | undefined
        return { level: headingLevel(p?.headerLevel), text: stripMarks(p?.headerTitle), id: slugify(p?.headerTitle) }
      })
      .filter((h) => h.level === 2 && h.id)
  )

  const active = ref<string | null>(null)

  let ticking = false

  function update() {
    if (ticking) return
    ticking = true
    requestAnimationFrame(() => {
      // The last heading that has passed the top third of the viewport is the current section.
      const line = window.innerHeight * 0.3
      let current: string | null = null
      for (const h of headings.value) {
        const el = document.getElementById(h.id)
        if (el && el.getBoundingClientRect().top <= line) current = h.id
      }
      active.value = current ?? headings.value[0]?.id ?? null
      ticking = false
    })
  }

  onMounted(() => {
    update()
    window.addEventListener('scroll', update, { passive: true })
  })
  onBeforeUnmount(() => window.removeEventListener('scroll', update))
</script>
