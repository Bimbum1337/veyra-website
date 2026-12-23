<template>
  <div class="page-section container">
    <div style="margin-bottom: 16px">
      <router-link to="/ranking" class="btn btn-obsidian btn-sm">
        <ArrowLeft :size="14" /> Back to Rankings
      </router-link>
    </div>

    <div v-if="loading" class="panel-ornate" style="padding: 60px; text-align: center">
      <div class="font-display text-gold">Consulting Guild Archives...</div>
    </div>

    <div v-else-if="!guild" class="panel-ornate empty-state" style="padding: 60px">
      <Shield :size="40" class="text-gold" />
      <h3>Guild Not Found</h3>
      <p>No record of guild <strong>{{ route.params.name }}</strong>.</p>
    </div>

    <template v-else>
      <div class="guild-hero panel-ornate">
        <div class="gh-crest">
          <img :src="getGuildCrestUrl(pick(guild, ['crestBase64', 'CrestBase64', 'crest', 'Crest', 'guildCrest', 'GuildCrest'])) || '/assets/veyra/veyra_icon_emblem.jpg'" alt="Crest" />
        </div>
        <div class="gh-info">
          <div class="page-eyebrow" style="margin-bottom: 8px">Guild Hall</div>
          <h1 class="font-display text-gradient-gold" style="margin: 0; font-size: 32px">{{ guildName }}</h1>
          <p class="gh-motto">"{{ pick(guild, ['masterComment', 'MasterComment', 'motto', 'Motto', 'notice', 'Notice'], 'Valor and honor above all.') }}"</p>
          <div class="gh-stats">
            <div class="gs-pill"><span>Level</span><strong class="tabular">{{ pick(guild, ['level', 'Level'], 1) }}</strong></div>
            <div class="gs-pill"><span>Members</span><strong class="tabular">{{ members.length }}</strong></div>
            <div class="gs-pill"><span>Item Points</span><strong class="tabular">{{ formatNumber(pick(guild, ['totalItemPoints', 'TotalItemPoints', 'gatheredSp', 'GatheredSp', 'points', 'Points', 'guildPoints', 'GuildPoints'], 0)) }}</strong></div>
            <div class="gs-pill" v-if="pick(guild, ['fortressName', 'FortressName', 'fortress', 'Fortress', 'territory', 'Territory'])">
              <span>Fortress</span><strong>{{ pick(guild, ['fortressName', 'FortressName', 'fortress', 'Fortress', 'territory', 'Territory']) }}</strong>
            </div>
            <router-link
              v-if="Number(pick(guild, ['allianceId', 'AllianceId', 'unionId', 'UnionId'], 0)) > 0"
              :to="'/ranking/union/' + pick(guild, ['allianceId', 'AllianceId', 'unionId', 'UnionId'])"
              class="gs-pill link"
            >
              <span>Union Alliance</span><strong>View →</strong>
            </router-link>
          </div>
        </div>
      </div>

      <!-- Roster Table -->
      <div class="panel-ornate" style="margin-top: 22px">
        <div class="panel-header">
          <h3 class="panel-title"><Users :size="15" /> Guild Roster ({{ filteredMembers.length }})</h3>
          <input v-model="search" type="text" class="input" placeholder="Search member..." style="max-width: 240px; padding: 6px 11px" />
        </div>
        <div class="table-wrap">
          <table class="mmo-table">
            <thead>
              <tr>
                <th>Character</th>
                <th>Level</th>
                <th>Role</th>
                <th>Status</th>
                <th>Contribution</th>
              </tr>
            </thead>
            <tbody>
              <tr
                v-for="(m, i) in filteredMembers"
                :key="i"
                style="cursor: pointer"
                @click="router.push('/ranking/player/' + encodeURIComponent(pick(m, ['name', 'Name', 'charName', 'CharName'], '')))"
              >
                <td style="font-weight: 700; color: #f4f1ea">{{ pick(m, ['name', 'Name', 'charName', 'CharName'], '—') }}</td>
                <td class="tabular">{{ pick(m, ['level', 'Level', 'charLevel', 'CharLevel'], '—') }}</td>
                <td><span class="badge badge-gold">{{ memberRole(m) }}</span></td>
                <td>
                  <span class="badge" :class="pick(m, ['isOnline', 'IsOnline', 'online', 'Online']) ? 'badge-online' : 'badge-offline'">
                    {{ pick(m, ['isOnline', 'IsOnline', 'online', 'Online']) ? 'Online' : 'Offline' }}
                  </span>
                </td>
                <td class="tabular text-gold">{{ formatNumber(pick(m, ['gpDonation', 'GpDonation', 'contribution', 'Contribution', 'gp', 'Gp', 'points', 'Points'], 0)) }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </template>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ArrowLeft, Shield, Users } from 'lucide-vue-next'
import { api } from '@/api/client'
import { formatNumber, getGuildCrestUrl, pick } from '@/utils/format'

const route = useRoute()
const router = useRouter()
const loading = ref(true)
const guild = ref<any>(null)
const search = ref('')

const guildName = computed(() => pick(guild.value, ['name', 'Name', 'guildName', 'GuildName'], String(route.params.name || '')))
const members = computed<any[]>(() => pick(guild.value, ['members', 'Members', 'roster', 'Roster'], []) || [])
const filteredMembers = computed(() => {
  const q = search.value.trim().toLowerCase()
  if (!q) return members.value
  return members.value.filter((m) => String(pick(m, ['name', 'Name', 'charName', 'CharName'], '')).toLowerCase().includes(q))
})

function memberRole(m: any): string {
  const explicit = pick<string>(m, ['role', 'Role', 'rankName', 'RankName', 'title', 'Title'], '')
  if (explicit) return explicit
  const cls = Number(pick(m, ['memberClass', 'MemberClass'], 10))
  return cls === 0 ? 'Master' : 'Member'
}

async function load(name: string) {
  if (!name) return
  loading.value = true
  try {
    const res = await api.guildDetail(name)
    guild.value = res?.data ?? res?.Data ?? res
  } catch {
    guild.value = null
  } finally {
    loading.value = false
  }
}

watch(() => route.params.name, (n) => load(String(n || '')), { immediate: true })
</script>

<style scoped>
.guild-hero {
  display: flex;
  gap: 24px;
  align-items: center;
  padding: 28px;
  flex-wrap: wrap;
}
.gh-crest {
  width: 112px;
  height: 112px;
  border-radius: 14px;
  border: 2px solid var(--border-gold);
  background: #060910;
  overflow: hidden;
  flex-shrink: 0;
  box-shadow: var(--shadow-gold);
}
.gh-crest img { width: 100%; height: 100%; object-fit: cover; }
.gh-motto { color: var(--text-secondary); font-style: italic; margin: 8px 0 16px; }
.gh-stats { display: flex; flex-wrap: wrap; gap: 10px; }
.gs-pill {
  padding: 8px 14px;
  border-radius: 8px;
  background: rgba(255,255,255,0.04);
  border: 1px solid rgba(255,255,255,0.08);
  display: flex;
  flex-direction: column;
}
.gs-pill span { font-size: 10px; text-transform: uppercase; letter-spacing: 0.1em; color: var(--text-muted); }
.gs-pill strong { font-size: 15px; color: var(--gold-200); }
.gs-pill.link:hover { border-color: var(--gold-200); }
</style>
