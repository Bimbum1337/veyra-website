<template>
  <div>
    <div class="mgr-head">
      <h1 class="font-display text-gradient-gold" style="margin: 0">Downloads Manager</h1>
      <button class="btn btn-gold btn-sm" @click="openNew">+ Add Mirror</button>
    </div>

    <div class="panel-ornate">
      <div class="table-wrap">
        <table class="mmo-table">
          <thead><tr><th>Title</th><th>Size</th><th>Tags</th><th>URL</th><th style="text-align: right">Actions</th></tr></thead>
          <tbody>
            <tr v-for="d in list" :key="pick(d, ['linkId', 'LinkId', 'id', 'Id'])">
              <td style="font-weight: 700">{{ pick(d, ['title', 'Title', 'name', 'Name']) }}</td>
              <td>{{ formatBytes(pick(d, ['sizeBytes', 'SizeBytes'], 0)) || pick(d, ['size', 'Size'], '—') }}</td>
              <td>{{ pick(d, ['tags', 'Tags', 'version', 'Version'], '—') }}</td>
              <td style="max-width: 240px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap">{{ pick(d, ['url', 'Url']) }}</td>
              <td style="text-align: right">
                <button class="btn btn-obsidian btn-sm" @click="edit(d)">Edit</button>
                <button class="btn btn-danger btn-sm" style="margin-left: 6px" @click="remove(d)">Delete</button>
              </td>
            </tr>
            <tr v-if="!list.length"><td colspan="5" style="text-align: center; padding: 28px; color: var(--text-muted)">No download mirrors configured.</td></tr>
          </tbody>
        </table>
      </div>
    </div>

    <Teleport to="body">
      <div v-if="editing" class="modal-backdrop" @click.self="editing = null">
        <div class="modal-card" style="padding: 24px">
          <h3 class="font-display text-gold" style="margin: 0 0 16px">{{ editing.linkId ? 'Edit Mirror' : 'Add Mirror' }}</h3>
          <form @submit.prevent="save">
            <div class="form-group"><label class="form-label">Title</label><input v-model="editing.title" class="input" required /></div>
            <div class="form-group"><label class="form-label">URL</label><input v-model="editing.url" class="input" required /></div>
            <div class="form-group"><label class="form-label">Size (Bytes)</label><input v-model.number="editing.sizeBytes" type="number" min="0" class="input" placeholder="3221225472" /></div>
            <div class="form-group"><label class="form-label">Tags (max 50 chars)</label><input v-model="editing.tags" maxlength="50" class="input" placeholder="Full Client, v1.0" /></div>
            <div class="form-group"><label class="form-label">Description (max 50 chars)</label><input v-model="editing.description" maxlength="50" class="input" placeholder="Direct CDN Mirror" /></div>
            <div style="display: flex; justify-content: flex-end; gap: 10px">
              <button type="button" class="btn btn-obsidian" @click="editing = null">Cancel</button>
              <button type="submit" class="btn btn-gold">Save</button>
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
import { extractArray, formatBytes, pick } from '@/utils/format'

const site = useSiteStore()
const list = ref<any[]>([])
const editing = ref<any>(null)

async function load() { try { list.value = extractArray(await api.adminDownloads()) } catch { list.value = [] } }
function openNew() { editing.value = { linkId: null, title: '', url: '', tags: '', sizeBytes: 0, description: '', imageUrl: null } }
function edit(d: any) {
  editing.value = {
    linkId: pick(d, ['linkId', 'LinkId', 'id', 'Id']),
    title: pick(d, ['title', 'Title', 'name', 'Name'], ''),
    url: pick(d, ['url', 'Url'], ''),
    tags: pick(d, ['tags', 'Tags'], ''),
    sizeBytes: Number(pick(d, ['sizeBytes', 'SizeBytes'], 0)),
    description: pick(d, ['description', 'Description'], ''),
    imageUrl: pick(d, ['imageUrl', 'ImageUrl'], null)
  }
}
async function save() {
  try {
    await api.adminSaveDownload({
      linkId: editing.value.linkId || null,
      title: editing.value.title,
      url: editing.value.url,
      tags: editing.value.tags || null,
      sizeBytes: Number(editing.value.sizeBytes) || 0,
      description: editing.value.description || null,
      imageUrl: editing.value.imageUrl || null
    })
    editing.value = null
    site.notify('Mirror saved!', 'success')
    load()
  } catch (err: any) { site.notify(err.message || 'Save failed.', 'error') }
}
async function remove(d: any) {
  const ok = await site.confirm({ title: 'Delete Mirror', message: `Delete "${pick(d, ['title', 'Title', 'name', 'Name'])}"?`, danger: true })
  if (!ok) return
  try { await api.adminDeleteDownload(pick(d, ['linkId', 'LinkId', 'id', 'Id'])); site.notify('Deleted.', 'info'); load() }
  catch (err: any) { site.notify(err.message || 'Delete failed.', 'error') }
}
onMounted(load)
</script>

<style scoped>
.mgr-head { display: flex; justify-content: space-between; align-items: center; margin-bottom: 18px; flex-wrap: wrap; gap: 10px; }
</style>
