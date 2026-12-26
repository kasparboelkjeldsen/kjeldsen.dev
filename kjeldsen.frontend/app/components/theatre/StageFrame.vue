<template>
  <svg v-for="side in ['', 'is-right']" :key="`c${side}`" class="paper-art stage-curtain" :class="side" viewBox="0 0 330 900" preserveAspectRatio="none" aria-hidden="true" v-html="STAGE.curtain" />
  <svg v-for="side in ['', 'is-right']" :key="`p${side}`" class="paper-art stage-column" :class="side" viewBox="0 0 200 900" aria-hidden="true" v-html="STAGE.column" />
  <div class="stage-layer stage-front stage-valance">
    <!-- The name of the house. -->
    <svg class="paper-art" viewBox="0 0 1800 900" aria-hidden="true">
      <g v-html="STAGE.valance" />
      <g v-html="STAGE.motto" />
      <text x="900" y="78" text-anchor="middle" font-size="50" fill="#3544b1">kjeldsen.dev</text>
    </svg>
  </div>
  <div class="stage-layer stage-front"><svg class="paper-art" viewBox="0 0 1800 900" aria-hidden="true" v-html="STAGE.lamps" /></div>
</template>

<script setup lang="ts">
  /** What stands round any big stage: the drawn curtains, the columns, the valance and the lamps. */
  import { STAGE } from '~/theatre/stage'
</script>
