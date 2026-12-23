<template>
  <div>
    <div class="mgr-head">
      <h1 class="font-display text-gradient-gold" style="margin: 0">Ranking Tabs Manager</h1>
      <button class="btn btn-gold btn-sm" @click="editing = { tabId: null, code: '', title: '', iconKey: 'trophy', sortOrder: 1, isEnabled: true }">+ Add Tab</button>
    </div>

    <div class="panel-ornate">
      <div class="table-wrap">
        <table class="mmo-table">
          <thead><tr><th>Code</th><th>Title</th><th>Order</th><th>Status</th><th style="text-align: right">Actions</th></tr></thead>
          <tbody>
            <tr v-for="t in list" :key="pick(t, ['tabId', 'TabId', 'id', 'Id', 'code', 'Code'])">
              <td><code>{{ pick(t, ['code', 'Code', 'key', 'Key', 'slug', 'Slug']) }}</code></td>
              <td style="font-weight: 700">{{ pick(t, ['title', 'Title', 'label', 'Label']) }}</td>
              <td class="tabular">{{ pick(t, ['sortOrder', 'SortOrder'], 1) }}</td>
              <td><span class="badge" :class="pick(t, ['isEnabled', 'IsEnabled'], true) ? 'badge-online' : 'badge-offline'">{{ pick(t, ['isEnabled', 'IsEnabled'], true) ? 'Enabled' : 'Hidden' }}</span></td>
              <td style="text-align: right">
                <button class="btn btn-obsidian btn-sm" @click="editing = { tabId: pick(t, ['tabId', 'TabId', 'id', 'Id']), code: pick(t, ['code', 'Code', 'key', 'Key']), title: pick(t, ['title', 'Title', 'label', 'Label']), iconKey: pick(t, ['iconKey', 'IconKey'], 'trophy'), sortOrder: Number(pick(t, ['sortOrder', 'SortOrder'], 1)), isEnabled: Boolean(pick(t, ['isEnabled', 'IsEnabled'], true)) }">Edit</button>
                <button class="btn btn-danger btn-sm" style="margin-left: 6px" @click="remove(t)">Delete</button>
              </td>
            </tr>
            <tr v-if="!list.length"><td colspan="5" style="text-align: center; padding: 28px; color: var(--text-muted)">No custom ranking tabs.</td></tr>
          </tbody>
        </table>
      </div>
    </div>

    <Teleport to="body">
      <div v-if="editing" class="modal-backdrop" @click.self="editing = null">
        <div class="modal-card" style="padding: 24px">
          <h3 class="font-display text-gold" style="margin: 0 0 16px">{{ editing.tabId ? 'Edit Tab' : 'Add Ranking Tab' }}</h3>
          <form @submit.prevent="save">
            <div class="form-group"><label class="form-label">Code (whitelisted)</label><input v-model="editing.code" class="input" placeholder="itempoints / level / guild / pvp" required /></div>
            <div class="form-group"><label class="form-label">Title</label><input v-model="editing.title" class="input" placeholder="Top Players" required /></div>
            <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 12px">
              <div class="form-group"><label class="form-label">Icon Key</label><input v-model="editing.iconKey" class="input" placeholder="trophy" /></div>
              <div class="form-group"><label class="form-label">Sort Order</label><input v-model.number="editing.sortOrder" type="number" class="input" /></div>
            </div>
            <div class="form-group">
              <label style="display: flex; align-items: center; gap: 8px; cursor: pointer">
                <input v-model="editing.isEnabled" type="checkbox" /> Enabled
              </label>
            </div>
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
import { extractArray, pick } from '@/utils/format'

const site = useSiteStore()
const list = ref<any[]>([])
const editing = ref<any>(null)

async function load() { try { list.value = extractArray(await api.adminRankingTabs()) } catch { list.value = [] } }
async function save() {
  try {
    await api.adminSaveRankingTab({
      tabId: editing.value.tabId || null,
      code: editing.value.code,
      title: editing.value.title,
      iconKey: editing.value.iconKey || 'trophy',
      sortOrder: Number(editing.value.sortOrder) || 1,
      isEnabled: Boolean(editing.value.isEnabled ?? true)
    })
    editing.value = null
    site.notify('Saved!', 'success')
    load()
  } catch (err: any) { site.notify(err.message || 'Save failed.', 'error') }
}
async function remove(t: any) {
  const ok = await site.confirm({ title: 'Delete Tab', message: `Delete "${pick(t, ['title', 'Title', 'label', 'Label'])}"?`, danger: true })
  if (!ok) return
  try { await api.adminDeleteRankingTab(pick(t, ['tabId', 'TabId', 'id', 'Id'])); site.notify('Deleted.', 'info'); load() }
  catch (err: any) { site.notify(err.message || 'Delete failed.', 'error') }
}
onMounted(load)
</script>

<style scoped>
.mgr-head { display: flex; justify-content: space-between; align-items: center; margin-bottom: 18px; flex-wrap: wrap; gap: 10px; }
</style>
