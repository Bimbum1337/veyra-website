<template>
  <div class="page-section container">
    <div class="page-header">
      <div class="page-eyebrow"><Newspaper :size="13" /> {{ t('veyra.news.eyebrow') }}</div>
      <h1 class="page-title">{{ t('veyra.news.title') }}</h1>
      <p class="page-subtitle">{{ t('veyra.news.subtitle') }}</p>
    </div>

    <div v-if="categories.length > 1" class="cat-bar">
      <button
        v-for="cat in categories"
        :key="cat"
        class="chip"
        :class="{ active: activeCat === cat }"
        @click="activeCat = cat"
      >
        {{ cat }}
      </button>
    </div>

    <div v-if="loading" class="skeleton" style="height: 280px"></div>

    <template v-else-if="filtered.length">
      <!-- Featured -->
      <div class="panel-ornate featured-article" @click="selected = filtered[0]">
        <img :src="imgFor(filtered[0], 0)" alt="Featured" class="fa-img" />
        <div class="fa-body">
          <div class="badge badge-gold" style="margin-bottom: 10px">{{ pick(filtered[0], ['category', 'Category'], 'Announcement') }}</div>
          <h2 class="font-display text-gradient-gold">{{ pick(filtered[0], ['title', 'Title'], 'Realm Update') }}</h2>
          <p>{{ strip(pick(filtered[0], ['summary', 'Summary', 'content', 'Content'], '')) }}</p>
          <span class="fa-date">{{ formatDate(pick(filtered[0], ['publishedAtUtc', 'PublishedAtUtc', 'createdAt', 'CreatedAt', 'date', 'Date'])) }}</span>
        </div>
      </div>

      <!-- Grid -->
      <div class="news-grid" v-if="filtered.length > 1">
        <div v-for="(n, idx) in filtered.slice(1)" :key="idx" class="panel-ornate news-card" @click="selected = n">
          <img :src="imgFor(n, idx + 1)" alt="News" class="nc-img" />
          <div class="nc-body">
            <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 6px">
              <span class="badge badge-gold" style="font-size: 9.5px">{{ pick(n, ['category', 'Category'], 'News') }}</span>
              <span style="font-size: 11px; color: var(--text-muted)">{{ formatDate(pick(n, ['publishedAtUtc', 'PublishedAtUtc', 'createdAt', 'CreatedAt', 'date', 'Date'])) }}</span>
            </div>
            <h3 class="font-display">{{ pick(n, ['title', 'Title'], 'Update') }}</h3>
            <p>{{ strip(pick(n, ['summary', 'Summary', 'content', 'Content'], '')) }}</p>
          </div>
        </div>
      </div>
    </template>

    <div v-else class="panel-ornate empty-state" style="padding: 64px">
      <h3>No News Published Yet</h3>
      <p>Stay tuned for upcoming Open Beta announcements and patch notes.</p>
    </div>

    <!-- Rich Reader Modal -->
    <Teleport to="body">
      <div v-if="selected" class="modal-backdrop" @click.self="selected = null">
        <div class="modal-card reader-modal">
          <img :src="imgFor(selected, 0)" class="rm-hero" alt="Article" />
          <div class="rm-body">
            <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 10px">
              <span class="badge badge-gold">{{ pick(selected, ['category', 'Category'], 'News') }}</span>
              <span style="font-size: 12px; color: var(--text-muted)">{{ formatDate(pick(selected, ['publishedAtUtc', 'PublishedAtUtc', 'createdAt', 'CreatedAt', 'date', 'Date'])) }}</span>
            </div>
            <h2 class="font-display text-gradient-gold" style="margin: 0 0 14px">{{ pick(selected, ['title', 'Title'], 'Article') }}</h2>
            <div class="rm-content" v-html="pick(selected, ['content', 'Content', 'body', 'Body', 'summary', 'Summary'], '')"></div>
            <div style="text-align: right; margin-top: 22px">
              <button class="btn btn-obsidian" @click="selected = null">Close</button>
            </div>
          </div>
        </div>
      </div>
    </Teleport>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { Newspaper } from 'lucide-vue-next'
import { api } from '@/api/client'
import { extractArray, formatDate, pick } from '@/utils/format'

const { t } = useI18n()

const items = ref<any[]>([])
const loading = ref(true)
const activeCat = ref('All')
const selected = ref<any>(null)

const fallbacks = [
  '/assets/veyra/veyra_loading_alexandria.png',
  '/assets/veyra/veyra_loading_baghdad.png',
  '/assets/veyra/veyra_loading_jupiter.png',
  '/assets/veyra/veyra_loading_arena.png'
]

const categories = computed(() => {
  const set = new Set<string>(['All'])
  for (const n of items.value) {
    const c = pick<string>(n, ['category', 'Category'])
    if (c) set.add(c)
  }
  return Array.from(set)
})
const filtered = computed(() =>
  activeCat.value === 'All' ? items.value : items.value.filter((n) => pick(n, ['category', 'Category']) === activeCat.value)
)

function imgFor(n: any, idx: number) {
  return pick(n, ['image', 'Image', 'imageUrl', 'ImageUrl', 'thumbnail', 'Thumbnail']) || fallbacks[idx % fallbacks.length]
}
function strip(s: string) {
  return String(s || '').replace(/<[^>]+>/g, '').slice(0, 180)
}

onMounted(async () => {
  try {
    const res = await api.news({ limit: 30 })
    items.value = extractArray(res)
  } catch {
    items.value = []
  } finally {
    loading.value = false
  }
})
</script>

<style scoped>
.cat-bar { display: flex; justify-content: center; flex-wrap: wrap; gap: 8px; margin-bottom: 24px; }
.chip {
  padding: 6px 14px;
  border-radius: 999px;
  border: 1px solid rgba(255,255,255,0.12);
  background: rgba(11,15,26,0.75);
  color: var(--text-secondary);
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
}
.chip.active { background: linear-gradient(135deg, #f5d487, #d9a441); color: #0b0d14; border-color: #fff0c2; }

.featured-article {
  display: grid;
  grid-template-columns: 1.2fr 1fr;
  overflow: hidden;
  cursor: pointer;
  margin-bottom: 22px;
}
.fa-img { width: 100%; height: 290px; object-fit: cover; }
.fa-body { padding: 28px; display: flex; flex-direction: column; justify-content: center; }
.fa-body h2 { margin: 0 0 10px; font-size: 24px; }
.fa-body p { color: var(--text-secondary); font-size: 14px; margin: 0 0 14px; }
.fa-date { font-size: 12px; color: var(--text-muted); }

.news-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(300px, 1fr)); gap: 18px; }
.news-card { overflow: hidden; cursor: pointer; transition: transform 0.2s ease; }
.news-card:hover { transform: translateY(-4px); border-color: var(--gold-200); }
.nc-img { width: 100%; height: 165px; object-fit: cover; }
.nc-body { padding: 16px; }
.nc-body h3 { margin: 0 0 6px; font-size: 16px; color: #fff6dc; }
.nc-body p { margin: 0; font-size: 13px; color: var(--text-secondary); }

.reader-modal { max-width: 780px; }
.rm-hero { width: 100%; height: 240px; object-fit: cover; }
.rm-body { padding: 24px; }
.rm-content { color: var(--text-secondary); line-height: 1.7; font-size: 14.5px; }
@media (max-width: 820px) { .featured-article { grid-template-columns: 1fr; } }
</style>
