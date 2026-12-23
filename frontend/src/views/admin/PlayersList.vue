<template>
  <div>
    <h1 class="font-display text-gradient-gold" style="margin: 0 0 18px">GM Players Directory</h1>

    <div class="panel-ornate" style="padding: 16px; margin-bottom: 18px; display: flex; gap: 10px; flex-wrap: wrap">
      <input v-model="search" type="text" class="input" placeholder="Search character name or account ID..." style="flex: 1; min-width: 240px" @keyup.enter="fetchPlayers" />
      <button class="btn btn-gold" @click="fetchPlayers">Search</button>
    </div>

    <div class="panel-ornate">
      <div class="table-wrap">
        <table class="mmo-table">
          <thead><tr><th>ID</th><th>Character</th><th>Level</th><th>Gold</th><th>Status</th><th style="text-align: right">Inspect</th></tr></thead>
          <tbody>
            <tr v-for="p in players" :key="pick(p, ['id', 'Id', 'charId', 'CharID'])">
              <td class="tabular">{{ pick(p, ['id', 'Id', 'charId', 'CharID']) }}</td>
              <td style="font-weight: 700; color: #f4f1ea">{{ pick(p, ['name', 'Name', 'charName', 'CharName']) }}</td>
              <td class="tabular">{{ pick(p, ['level', 'Level', 'curLevel', 'CurLevel'], 1) }}</td>
              <td class="tabular" v-html="formatGoldHtml(pick(p, ['gold', 'Gold'], 0))"></td>
              <td><span class="badge" :class="pick(p, ['isOnline', 'IsOnline', 'online', 'Online']) ? 'badge-online' : 'badge-offline'">{{ pick(p, ['isOnline', 'IsOnline', 'online', 'Online']) ? 'Online' : 'Offline' }}</span></td>
              <td style="text-align: right">
                <router-link :to="'/admin/game-features/players/' + pick(p, ['id', 'Id', 'charId', 'CharID'])" class="btn btn-gold btn-sm">
                  Inspect Gear
                </router-link>
              </td>
            </tr>
            <tr v-if="!players.length"><td colspan="6" style="text-align: center; padding: 30px; color: var(--text-muted)">{{ loading ? 'Searching...' : 'No players matched.' }}</td></tr>
          </tbody>
        </table>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { api } from '@/api/client'
import { extractArray, formatGoldHtml, pick } from '@/utils/format'

const search = ref('')
const players = ref<any[]>([])
const loading = ref(false)

async function fetchPlayers() {
  loading.value = true
  try {
    players.value = extractArray(await api.adminPlayers({ q: search.value.trim() || undefined, page: 1, pageSize: 40 }))
  } catch { players.value = [] }
  finally { loading.value = false }
}

onMounted(fetchPlayers)
</script>
