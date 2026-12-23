<template>
  <div>
    <div class="mgr-head">
      <h1 class="font-display text-gradient-gold" style="margin: 0">Streams Manager</h1>
      <button class="btn btn-gold btn-sm" @click="editing = { streamId: null, displayName: '', platform: 'Twitch', channel: '', avatarUrl: '' }">+ Add Stream</button>
    </div>

    <div class="panel-ornate">
      <div class="table-wrap">
        <table class="mmo-table">
          <thead><tr><th>Display Name</th><th>Platform</th><th>Channel</th><th style="text-align: right">Actions</th></tr></thead>
          <tbody>
            <tr v-for="s in list" :key="pick(s, ['streamId', 'StreamId', 'id', 'Id'])">
              <td style="font-weight: 700">{{ pick(s, ['displayName', 'DisplayName', 'title', 'Title', 'name', 'Name']) }}</td>
              <td><span class="badge badge-violet">{{ pick(s, ['platform', 'Platform'], 'Twitch') }}</span></td>
              <td>{{ pick(s, ['channel', 'Channel', 'url', 'Url']) }}</td>
              <td style="text-align: right">
                <button class="btn btn-obsidian btn-sm" @click="editing = { streamId: pick(s, ['streamId', 'StreamId', 'id', 'Id']), displayName: pick(s, ['displayName', 'DisplayName', 'title', 'Title']), platform: pick(s, ['platform', 'Platform'], 'Twitch'), channel: pick(s, ['channel', 'Channel', 'url', 'Url']), avatarUrl: pick(s, ['avatarUrl', 'AvatarUrl'], '') }">Edit</button>
                <button class="btn btn-danger btn-sm" style="margin-left: 6px" @click="remove(s)">Delete</button>
              </td>
            </tr>
            <tr v-if="!list.length"><td colspan="4" style="text-align: center; padding: 28px; color: var(--text-muted)">No streams added yet.</td></tr>
          </tbody>
        </table>
      </div>
    </div>

    <Teleport to="body">
      <div v-if="editing" class="modal-backdrop" @click.self="editing = null">
        <div class="modal-card" style="padding: 24px">
          <h3 class="font-display text-gold" style="margin: 0 0 16px">{{ editing.streamId ? 'Edit Stream' : 'Add Stream' }}</h3>
          <form @submit.prevent="save">
            <div class="form-group"><label class="form-label">Display Name</label><input v-model="editing.displayName" class="input" required /></div>
            <div class="form-group"><label class="form-label">Platform</label><select v-model="editing.platform" class="select"><option>Twitch</option><option>YouTube</option><option>Kick</option></select></div>
            <div class="form-group"><label class="form-label">Channel Handle / URL</label><input v-model="editing.channel" class="input" placeholder="veyraonline" required /></div>
            <div class="form-group"><label class="form-label">Avatar URL (optional)</label><input v-model="editing.avatarUrl" class="input" /></div>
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

async function load() { try { list.value = extractArray(await api.adminStreams()) } catch { list.value = [] } }
async function save() {
  try {
    await api.adminSaveStream({
      streamId: editing.value.streamId || null,
      platform: editing.value.platform || 'Twitch',
      channel: editing.value.channel,
      displayName: editing.value.displayName,
      avatarUrl: editing.value.avatarUrl || null
    })
    editing.value = null
    site.notify('Stream saved!', 'success')
    load()
  } catch (err: any) { site.notify(err.message || 'Save failed.', 'error') }
}
async function remove(s: any) {
  const ok = await site.confirm({ title: 'Delete Stream', message: `Remove "${pick(s, ['displayName', 'DisplayName', 'title', 'Title'])}"?`, danger: true })
  if (!ok) return
  try { await api.adminDeleteStream(pick(s, ['streamId', 'StreamId', 'id', 'Id'])); site.notify('Deleted.', 'info'); load() }
  catch (err: any) { site.notify(err.message || 'Delete failed.', 'error') }
}
onMounted(load)
</script>

<style scoped>
.mgr-head { display: flex; justify-content: space-between; align-items: center; margin-bottom: 18px; flex-wrap: wrap; gap: 10px; }
</style>
