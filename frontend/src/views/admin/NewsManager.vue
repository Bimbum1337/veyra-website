<template>
  <div>
    <div class="mgr-head">
      <h1 class="font-display text-gradient-gold" style="margin: 0">News Manager</h1>
      <button class="btn btn-gold btn-sm" @click="openNew">+ New Article</button>
    </div>

    <div class="panel-ornate">
      <div class="table-wrap">
        <table class="mmo-table">
          <thead><tr><th>Title</th><th>Category</th><th>Date</th><th style="text-align: right">Actions</th></tr></thead>
          <tbody>
            <tr v-for="n in list" :key="pick(n, ['newsId', 'NewsId', 'id', 'Id'])">
              <td style="font-weight: 700">{{ pick(n, ['title', 'Title']) }}</td>
              <td><span class="badge badge-gold">{{ pick(n, ['category', 'Category'], 'News') }}</span></td>
              <td>{{ formatDate(pick(n, ['publishedAtUtc', 'PublishedAtUtc', 'createdAt', 'CreatedAt', 'date', 'Date'])) }}</td>
              <td style="text-align: right">
                <button class="btn btn-obsidian btn-sm" @click="edit(n)">Edit</button>
                <button class="btn btn-danger btn-sm" style="margin-left: 6px" @click="remove(n)">Delete</button>
              </td>
            </tr>
            <tr v-if="!list.length"><td colspan="4" style="text-align: center; padding: 28px; color: var(--text-muted)">No articles yet.</td></tr>
          </tbody>
        </table>
      </div>
    </div>

    <Teleport to="body">
      <div v-if="editing" class="modal-backdrop" @click.self="editing = null">
        <div class="modal-card" style="padding: 24px">
          <h3 class="font-display text-gold" style="margin: 0 0 16px">{{ editing.newsId ? 'Edit Article' : 'New Article' }}</h3>
          <form @submit.prevent="save">
            <div class="form-group"><label class="form-label">Title</label><input v-model="editing.title" class="input" required /></div>
            <div class="form-group"><label class="form-label">Summary</label><input v-model="editing.summary" class="input" placeholder="Short summary..." /></div>
            <div class="form-group"><label class="form-label">Category</label><input v-model="editing.category" class="input" placeholder="Announcement / Patch Notes / Event" /></div>
            <div class="form-group"><label class="form-label">Image URL</label><input v-model="editing.imageUrl" class="input" placeholder="/assets/veyra/veyra_loading_alexandria.png" /></div>
            <div class="form-group"><label class="form-label">Content (HTML allowed)</label><textarea v-model="editing.content" class="textarea" rows="6" required></textarea></div>
            <div style="display: flex; justify-content: flex-end; gap: 10px">
              <button type="button" class="btn btn-obsidian" @click="editing = null">Cancel</button>
              <button type="submit" class="btn btn-gold">Save Article</button>
            </div>
          </form>
        </div>
      </div>
    </Teleport>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { api } from '@/api/client'
import { useSiteStore } from '@/stores/site'
import { extractArray, formatDate, pick } from '@/utils/format'

const site = useSiteStore()
const list = ref<any[]>([])
const editing = ref<any>(null)

async function load() {
  try { list.value = extractArray(await api.adminNews()) } catch { list.value = [] }
}
function openNew() { editing.value = { newsId: null, title: '', summary: '', category: 'Announcement', imageUrl: '', content: '' } }
function edit(n: any) {
  editing.value = {
    newsId: pick(n, ['newsId', 'NewsId', 'id', 'Id']),
    title: pick(n, ['title', 'Title'], ''),
    summary: pick(n, ['summary', 'Summary'], ''),
    category: pick(n, ['category', 'Category'], 'News'),
    imageUrl: pick(n, ['imageUrl', 'ImageUrl', 'image', 'Image'], ''),
    content: pick(n, ['content', 'Content'], '')
  }
}
async function save() {
  try {
    await api.adminSaveNews({
      newsId: editing.value.newsId || null,
      title: editing.value.title,
      summary: editing.value.summary || null,
      content: editing.value.content,
      category: editing.value.category || 'Announcement',
      imageUrl: editing.value.imageUrl || null
    })
    editing.value = null
    site.notify('Article saved!', 'success')
    load()
  } catch (err: any) { site.notify(err.message || 'Save failed.', 'error') }
}
async function remove(n: any) {
  const ok = await site.confirm({ title: 'Delete Article', message: `Delete "${pick(n, ['title', 'Title'])}"?`, danger: true, confirmText: 'Delete' })
  if (!ok) return
  try {
    await api.adminDeleteNews(pick(n, ['newsId', 'NewsId', 'id', 'Id']))
    site.notify('Article deleted.', 'info')
    load()
  } catch (err: any) { site.notify(err.message || 'Delete failed.', 'error') }
}
onMounted(load)
</script>

<style scoped>
.mgr-head { display: flex; justify-content: space-between; align-items: center; margin-bottom: 18px; flex-wrap: wrap; gap: 10px; }
</style>
