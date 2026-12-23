<template>
  <div>
    <h1 class="font-display text-gradient-gold" style="margin: 0 0 20px">Reseller Silk Terminal</h1>

    <div class="rs-grid">
      <div class="panel-ornate">
        <div class="panel-header"><h3 class="panel-title">Send Silk to Player</h3></div>
        <div class="panel-body">
          <div class="form-group">
            <label class="form-label">Search Character</label>
            <input v-model="query" type="text" class="input" placeholder="Type character name..." @input="searchChars" />
            <div v-if="results.length" class="ac-list">
              <button v-for="(c, i) in results" :key="i" class="ac-item" @click="selectChar(c)">
                <strong>{{ pick(c, ['name', 'Name', 'charName', 'CharName'], '') }}</strong>
                <span class="text-muted">Lv. {{ pick(c, ['level', 'Level'], 1) }}</span>
              </button>
            </div>
          </div>

          <div class="form-group">
            <label class="form-label">Selected Character</label>
            <input v-model="targetChar" type="text" class="input" placeholder="Character name" />
          </div>
          <div class="form-group">
            <label class="form-label">Silk Amount</label>
            <input v-model.number="amount" type="number" min="1" class="input" />
          </div>
          <button class="btn btn-gold" :disabled="sending || !targetChar || amount <= 0" @click="sendSilk">
            {{ sending ? 'Transferring...' : 'Send Silk' }}
          </button>
        </div>
      </div>

      <div class="panel-ornate">
        <div class="panel-header"><h3 class="panel-title">Transfer Logs</h3></div>
        <div class="table-wrap">
          <table class="mmo-table">
            <thead><tr><th>Target</th><th>Silk</th><th>Date</th></tr></thead>
            <tbody>
              <tr v-for="(l, i) in logs" :key="i">
                <td>{{ pick(l, ['targetCharName', 'TargetCharName', 'charName', 'CharName', 'target', 'Target'], '—') }}</td>
                <td class="tabular text-gold">{{ formatNumber(pick(l, ['silkAmount', 'SilkAmount', 'amount', 'Amount', 'silk', 'Silk'], 0)) }}</td>
                <td>{{ formatDateTime(pick(l, ['createdAtUtc', 'CreatedAtUtc', 'createdAt', 'CreatedAt', 'date', 'Date'])) }}</td>
              </tr>
              <tr v-if="!logs.length"><td colspan="3" style="text-align: center; color: var(--text-muted); padding: 24px">No transfers yet.</td></tr>
            </tbody>
          </table>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { api } from '@/api/client'
import { useSiteStore } from '@/stores/site'
import { extractArray, formatDateTime, formatNumber, pick } from '@/utils/format'

const site = useSiteStore()
const query = ref('')
const results = ref<any[]>([])
const targetChar = ref('')
const amount = ref(100)
const sending = ref(false)
const logs = ref<any[]>([])
let timer: number | null = null

function searchChars() {
  if (timer) clearTimeout(timer)
  if (!query.value.trim()) { results.value = []; return }
  timer = window.setTimeout(async () => {
    try {
      const res = await api.resellerSearchChar(query.value.trim())
      results.value = extractArray(res)
    } catch { results.value = [] }
  }, 280)
}

function selectChar(c: any) {
  targetChar.value = pick(c, ['name', 'Name', 'charName', 'CharName'], '')
  query.value = targetChar.value
  results.value = []
}

async function loadLogs() {
  try {
    logs.value = extractArray(await api.resellerLogs())
  } catch { logs.value = [] }
}

async function sendSilk() {
  sending.value = true
  try {
    await api.resellerAddSilk({ charName: targetChar.value.trim(), amount: amount.value })
    site.notify(`Sent ${formatNumber(amount.value)} Silk to ${targetChar.value}!`, 'success')
    loadLogs()
  } catch (err: any) {
    site.notify(err.message || 'Transfer failed.', 'error')
  } finally {
    sending.value = false
  }
}

onMounted(loadLogs)
</script>

<style scoped>
.rs-grid { display: grid; grid-template-columns: 1fr 1.2fr; gap: 20px; }
.ac-list { margin-top: 6px; border: 1px solid var(--border-gold); border-radius: 7px; background: #0a0f1c; overflow: hidden; }
.ac-item { width: 100%; display: flex; justify-content: space-between; padding: 9px 12px; border: 0; background: transparent; cursor: pointer; font-size: 13px; border-bottom: 1px solid rgba(255,255,255,0.05); }
.ac-item:hover { background: rgba(217,164,65,0.14); }
.text-muted { color: var(--text-muted); font-size: 12px; }
@media (max-width: 820px) { .rs-grid { grid-template-columns: 1fr; } }
</style>
