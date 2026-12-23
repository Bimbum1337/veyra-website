<template>
  <div>
    <h1 class="font-display text-gradient-gold" style="margin: 0 0 20px">Site Settings</h1>
    <div class="panel-ornate" style="max-width: 720px; padding: 24px">
      <form @submit.prevent="save">
        <div class="form-group"><label class="form-label">Site Name</label><input v-model="settings.siteName" class="input" /></div>
        <div class="form-group"><label class="form-label">Server Cap</label><input v-model="settings.ServerCap" class="input" placeholder="130" /></div>
        <div class="form-group"><label class="form-label">Mastery Cap</label><input v-model="settings.MasteryCap" class="input" placeholder="260" /></div>
        <div class="form-group"><label class="form-label">EXP / SP Rate</label><input v-model="settings.ExpRate" class="input" placeholder="3x / 2x" /></div>
        <div class="form-group"><label class="form-label">Drop Rate</label><input v-model="settings.DropRate" class="input" placeholder="5x" /></div>
        <div class="form-group"><label class="form-label">Gold Rate</label><input v-model="settings.GoldRate" class="input" placeholder="3x" /></div>
        <div class="form-group"><label class="form-label">Alchemy Rate</label><input v-model="settings.AlchemyRate" class="input" placeholder="Custom" /></div>
        <div class="form-group"><label class="form-label">Max Degree</label><input v-model="settings.MaxDegree" class="input" placeholder="15D" /></div>
        <div class="form-group"><label class="form-label">Discord Invite URL</label><input v-model="settings.discordUrl" class="input" /></div>
        <div class="form-group"><label class="form-label">Announcement Banner</label><input v-model="settings.bannerText" class="input" /></div>
        <button type="submit" class="btn btn-gold" :disabled="saving">{{ saving ? 'Saving...' : 'Save Settings' }}</button>
      </form>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { api } from '@/api/client'
import { useSiteStore } from '@/stores/site'
import { pick } from '@/utils/format'

const site = useSiteStore()
const saving = ref(false)
const settings = reactive({
  siteName: 'Veyra Online',
  ServerCap: '130',
  MasteryCap: '260',
  ExpRate: '3x / 2x',
  DropRate: '5x',
  GoldRate: '3x',
  AlchemyRate: 'Custom',
  MaxDegree: '15D',
  discordUrl: 'https://discord.gg/veyraonline',
  bannerText: ''
})

onMounted(async () => {
  try {
    const res = await api.adminSettings()
    const d = res?.data ?? res ?? {}
    settings.siteName = pick(d, ['siteName', 'SiteName'], settings.siteName)
    settings.ServerCap = String(pick(d, ['ServerCap', 'serverCap'], settings.ServerCap))
    settings.MasteryCap = String(pick(d, ['MasteryCap', 'masteryCap'], settings.MasteryCap))
    settings.ExpRate = String(pick(d, ['ExpRate', 'expRate'], settings.ExpRate))
    settings.DropRate = String(pick(d, ['DropRate', 'dropRate'], settings.DropRate))
    settings.GoldRate = String(pick(d, ['GoldRate', 'goldRate'], settings.GoldRate))
    settings.AlchemyRate = String(pick(d, ['AlchemyRate', 'alchemyRate'], settings.AlchemyRate))
    settings.MaxDegree = String(pick(d, ['MaxDegree', 'maxDegree'], settings.MaxDegree))
    settings.discordUrl = pick(d, ['discordUrl', 'DiscordUrl'], settings.discordUrl)
    settings.bannerText = pick(d, ['bannerText', 'BannerText'], '')
  } catch { /* defaults */ }
})

async function save() {
  saving.value = true
  try {
    const payload = Object.fromEntries(
      Object.entries(settings).map(([k, v]) => [k, String(v ?? '')])
    )
    await api.adminSaveSettings(payload)
    site.notify('Settings saved!', 'success')
  } catch (err: any) {
    site.notify(err.message || 'Save failed.', 'error')
  } finally {
    saving.value = false
  }
}
</script>
