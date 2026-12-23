<template>
  <div class="page-section container">
    <div v-if="loading" class="skeleton" style="height: 260px"></div>
    <article v-else-if="pageData" class="panel-ornate" style="padding: 36px; max-width: 920px; margin: 0 auto">
      <div class="page-eyebrow" style="margin-bottom: 12px">Information</div>
      <h1 class="font-display text-gradient-gold" style="margin: 0 0 20px; font-size: 32px">{{ pick(pageData, ['title', 'Title'], 'Page') }}</h1>
      <div class="cms-content" v-html="pick(pageData, ['content', 'Content', 'body', 'Body', 'html', 'Html'], '')"></div>
    </article>
    <div v-else class="panel-ornate empty-state" style="padding: 70px">
      <h3>Page Not Found</h3>
      <router-link to="/" class="btn btn-gold" style="margin-top: 12px">Return Home</router-link>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { api } from '@/api/client'
import { pick } from '@/utils/format'

const route = useRoute()
const loading = ref(true)
const pageData = ref<any>(null)

async function load(slug: string) {
  if (!slug) return
  loading.value = true
  try {
    const res = await api.pageBySlug(slug)
    pageData.value = res?.data ?? res?.Data ?? res
  } catch {
    pageData.value = null
  } finally {
    loading.value = false
  }
}

watch(() => route.params.slug, (s) => load(String(s || '')), { immediate: true })
</script>

<style scoped>
.cms-content {
  color: var(--text-secondary);
  line-height: 1.75;
  font-size: 15px;
}
.cms-content :deep(h2), .cms-content :deep(h3) {
  font-family: var(--font-display);
  color: var(--gold-200);
}
.cms-content :deep(a) { color: var(--arcane-cyan); text-decoration: underline; }
</style>
