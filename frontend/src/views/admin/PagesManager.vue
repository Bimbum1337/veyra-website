<template>
  <div>
    <div class="mgr-head">
      <h1 class="font-display text-gradient-gold" style="margin: 0">CMS Pages</h1>
      <button class="btn btn-gold btn-sm" @click="editing = { pageId: null, title: '', slug: '', content: '', isActive: true }">+ New Page</button>
    </div>

    <div class="panel-ornate">
      <div class="table-wrap">
        <table class="mmo-table">
          <thead><tr><th>Title</th><th>Slug</th><th style="text-align: right">Actions</th></tr></thead>
          <tbody>
            <tr v-for="p in list" :key="pick(p, ['pageId', 'PageId', 'id', 'Id'])">
              <td style="font-weight: 700">{{ pick(p, ['title', 'Title']) }}</td>
              <td><code>/p/{{ pick(p, ['slug', 'Slug']) }}</code></td>
              <td style="text-align: right">
                <button class="btn btn-obsidian btn-sm" @click="editing = { pageId: pick(p, ['pageId', 'PageId', 'id', 'Id']), title: pick(p, ['title', 'Title']), slug: pick(p, ['slug', 'Slug']), content: pick(p, ['content', 'Content'], ''), isActive: Boolean(pick(p, ['isActive', 'IsActive'], true)) }">Edit</button>
                <button class="btn btn-danger btn-sm" style="margin-left: 6px" @click="remove(p)">Delete</button>
              </td>
            </tr>
            <tr v-if="!list.length"><td colspan="3" style="text-align: center; padding: 28px; color: var(--text-muted)">No CMS pages yet.</td></tr>
          </tbody>
        </table>
      </div>
    </div>

    <Teleport to="body">
      <div v-if="editing" class="modal-backdrop" @click.self="editing = null">
        <div class="modal-card" style="padding: 24px">
          <h3 class="font-display text-gold" style="margin: 0 0 16px">{{ editing.pageId ? 'Edit Page' : 'New Page' }}</h3>
          <form @submit.prevent="save">
            <div class="form-group"><label class="form-label">Title</label><input v-model="editing.title" class="input" required /></div>
            <div class="form-group"><label class="form-label">Slug</label><input v-model="editing.slug" class="input" placeholder="server-rules" required /></div>
            <div class="form-group"><label class="form-label">Content (HTML)</label><textarea v-model="editing.content" class="textarea" rows="8" required></textarea></div>
            <div style="display: flex; justify-content: flex-end; gap: 10px">
              <button type="button" class="btn btn-obsidian" @click="editing = null">Cancel</button>
              <button type="submit" class="btn btn-gold">Save Page</button>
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
import { extractArray, pick } from '@/utils/format'

const site = useSiteStore()
const list = ref<any[]>([])
const editing = ref<any>(null)

async function load() { try { list.value = extractArray(await api.adminPages()) } catch { list.value = [] } }
async function save() {
  try {
    await api.adminSavePage({
      pageId: editing.value.pageId || null,
      slug: editing.value.slug,
      title: editing.value.title,
      content: editing.value.content,
      isActive: editing.value.isActive ?? true
    })
    editing.value = null
    site.notify('Page saved!', 'success')
    load()
    site.loadPages()
  } catch (err: any) { site.notify(err.message || 'Save failed.', 'error') }
}
async function remove(p: any) {
  const ok = await site.confirm({ title: 'Delete Page', message: `Delete "${pick(p, ['title', 'Title'])}"?`, danger: true })
  if (!ok) return
  try { await api.adminDeletePage(pick(p, ['pageId', 'PageId', 'id', 'Id'])); site.notify('Deleted.', 'info'); load(); site.loadPages() }
  catch (err: any) { site.notify(err.message || 'Delete failed.', 'error') }
}
onMounted(load)
</script>

<style scoped>
.mgr-head { display: flex; justify-content: space-between; align-items: center; margin-bottom: 18px; flex-wrap: wrap; gap: 10px; }
</style>
