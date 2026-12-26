<template>
  <NuxtLayout>
    <TheStage :title="title" scene="empty" />
    <div class="apron">
      <p class="apron-lead">{{ lede }}</p>
      <div class="apron-doors">
        <button type="button" class="btn btn-primary" @click="leave('/')">Back to the start</button>
        <button v-if="notFound" type="button" class="btn" @click="leave('/blog/')">Read the blog</button>
      </div>
      <p class="apron-note">{{ error.statusCode }}<template v-if="notFound">. The cat was here before you, and declines to say what happened.</template></p>
    </div>
  </NuxtLayout>
</template>

<script setup lang="ts">
  import type { NuxtError } from '#app'
  import TheStage from '~/components/theatre/TheStage.vue'

  const props = defineProps<{ error: NuxtError }>()

  const notFound = computed(() => props.error.statusCode === 404)

  const title = computed(() => (notFound.value ? 'No such show' : 'Technical difficulties'))
  const lede = computed(() =>
    notFound.value
      ? 'There is no page at this address. It may have moved, or it may never have existed.'
      : 'The page could not be rendered. It is probably the CMS, and it is probably temporary.'
  )

  useHead({ title: () => `${title.value} · kjeldsen.dev` })

  function leave(to: string) {
    clearError({ redirect: to })
  }
</script>
