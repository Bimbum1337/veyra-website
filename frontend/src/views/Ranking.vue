<template>
  <div class="page-section container">
    <div class="page-header">
      <div class="page-eyebrow"><Trophy :size="13" /> {{ t('veyra.ranking.eyebrow') }}</div>
      <h1 class="page-title">{{ t('veyra.ranking.title') }}</h1>
      <p class="page-subtitle">{{ t('veyra.ranking.subtitle') }}</p>
    </div>

    <!-- 12 Ranking Tabs -->
    <div class="tabs-bar">
      <button
        v-for="tab in tabs"
        :key="tab.key"
        class="tab-pill"
        :class="{ active: activeTab === tab.key }"
        @click="selectTab(tab.key)"
      >
        {{ tab.label }}
      </button>
    </div>

    <!-- Search & Info Bar -->
    <div class="rank-toolbar panel">
      <div class="search-box">
        <Search :size="16" class="s-icon" />
        <input
          v-model="search"
          type="text"
          class="input s-input"
          :placeholder="t('veyra.ranking.searchPlaceholder')"
          @input="debouncedFetch"
        />
      </div>
      <div class="toolbar-meta">
        <span class="badge badge-gold tabular">{{ formatNumber(total) }} {{ t('veyra.ranking.entries') }}</span>
        <button class="btn btn-obsidian btn-sm" @click="fetchData" :disabled="loading">
          <RefreshCw :size="13" :class="{ spin: loading }" /> {{ t('veyra.ranking.refresh') }}
        </button>
      </div>
    </div>

    <!-- Animated Top-3 Imperial Podium -->
    <div v-if="!loading && page === 1 && !search && podiumRows.length > 0" class="podium-grid">
      <div
        v-for="slot in podiumOrder"
        :key="slot.rank"
        class="podium-card panel-ornate"
        :class="'rank-' + slot.rank"
        @click="openRow(slot.row)"
      >
        <div class="podium-crown" v-if="slot.rank === 1">
          <Crown :size="30" />
        </div>
        <div class="podium-medal">#{{ slot.rank }}</div>
        <div v-if="isGuildTab || isUnionTab" class="podium-avatar">
          <img
            :src="getGuildCrestUrl(pick(slot.row, ['guildCrestBase64', 'GuildCrestBase64', 'crest', 'Crest', 'guildCrest', 'GuildCrest'])) || '/assets/veyra/veyra_icon_emblem.jpg'"
            alt="Guild"
          />
        </div>
        <div v-else class="podium-stage-3d">
          <div class="podium-pedestal"></div>
          <Character3DViewer
            :model-id="podiumModelId(slot.row)"
            :items="podiumItems(slot.row)"
            active-tab="equip"
            :compact="true"
            :auto-rotate="true"
          />
        </div>
        <h3 class="podium-name font-display">{{ rowName(slot.row) }}</h3>
        <div v-if="!isGuildTab && !isUnionTab" class="podium-sub">
          <img :src="pick(slot.row, ['raceIcon', 'RaceIcon']) || getRaceIcon(pick(slot.row, ['race', 'Race', 'country', 'Country']))" class="mini-icon" alt="Race" />
          <span>{{ pick(slot.row, ['secondaryName', 'SecondaryName', 'guild', 'Guild', 'guildName', 'GuildName'], 'Independent') }}</span>
        </div>
        <div class="podium-score tabular">
          {{ formatNumber(rowScore(slot.row)) }}
          <span>{{ activeTabObj.metric }}</span>
        </div>
      </div>
    </div>

    <!-- Table -->
    <div class="panel-ornate" style="margin-top: 22px">
      <div v-if="loading" class="panel-body">
        <div v-for="i in 8" :key="i" class="skeleton" style="height: 44px; margin-bottom: 10px"></div>
      </div>
      <div v-else-if="rows.length" class="table-wrap">
        <table class="mmo-table">
          <thead>
            <tr>
              <th style="width: 72px">Rank</th>
              <th>{{ isGuildTab ? 'Guild' : isUnionTab ? 'Union' : 'Character' }}</th>
              <th v-if="!isGuildTab && !isUnionTab">Race</th>
              <th v-if="!isGuildTab && !isUnionTab">Guild</th>
              <th v-if="isGuildTab">Master</th>
              <th v-if="isGuildTab || isUnionTab">Members</th>
              <th>Level</th>
              <th style="text-align: right">{{ activeTabObj.metric }}</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="(row, idx) in rows" :key="idx" class="rank-row" @click="openRow(row)">
              <td class="tabular">
                <span class="rank-num" :class="rankClass((page - 1) * pageSize + idx + 1)">
                  #{{ (page - 1) * pageSize + idx + 1 }}
                </span>
              </td>
              <td>
                <div class="cell-hero">
                  <img
                    v-if="isGuildTab || isUnionTab"
                    :src="getGuildCrestUrl(pick(row, ['guildCrestBase64', 'GuildCrestBase64', 'crest', 'Crest', 'guildCrest', 'GuildCrest'])) || '/assets/veyra/veyra_icon_emblem.jpg'"
                    class="row-crest"
                    alt="Crest"
                  />
                  <img
                    v-else
                    :src="pick(row, ['avatarIcon', 'AvatarIcon']) || getCharPortrait(pick(row, ['modelId', 'ModelId', 'refObjId', 'RefObjId'], 14717), false)"
                    class="row-avatar"
                    alt="Char"
                    @error="(e) => onImgFallback(e, '/assets/images/chars/14717.png')"
                  />
                  <div>
                    <div class="row-name-line">
                      <span class="row-name">{{ rowName(row) }}</span>
                      <img v-if="getHonorIcon(pick(row, ['honorRank', 'HonorRank', 'honorLevel', 'HonorLevel']))" :src="getHonorIcon(pick(row, ['honorRank', 'HonorRank', 'honorLevel', 'HonorLevel']))" class="badge-img" alt="Honor" />
                      <img v-if="getVipIcon(pick(row, ['vipLevel', 'VipLevel']))" :src="getVipIcon(pick(row, ['vipLevel', 'VipLevel']))" class="badge-img" alt="VIP" />
                      <img v-if="pick(row, ['jobIcon', 'JobIcon']) || getJobIcon(pick(row, ['jobType', 'JobType', 'job', 'Job']))" :src="pick(row, ['jobIcon', 'JobIcon']) || getJobIcon(pick(row, ['jobType', 'JobType', 'job', 'Job']))" class="badge-img" alt="Job" />
                    </div>
                  </div>
                </div>
              </td>
              <td v-if="!isGuildTab && !isUnionTab">
                <img :src="pick(row, ['raceIcon', 'RaceIcon']) || getRaceIcon(pick(row, ['race', 'Race', 'country', 'Country']))" class="mini-icon" alt="Race" />
              </td>
              <td v-if="!isGuildTab && !isUnionTab">
                <router-link
                  v-if="pick(row, ['secondaryName', 'SecondaryName', 'guild', 'Guild', 'guildName', 'GuildName']) && pick(row, ['secondaryName', 'SecondaryName', 'guild', 'Guild', 'guildName', 'GuildName']) !== 'None'"
                  :to="'/ranking/guild/' + encodeURIComponent(pick(row, ['secondaryName', 'SecondaryName', 'guild', 'Guild', 'guildName', 'GuildName']))"
                  class="text-gold"
                  @click.stop
                >
                  {{ pick(row, ['secondaryName', 'SecondaryName', 'guild', 'Guild', 'guildName', 'GuildName']) }}
                </router-link>
                <span v-else style="color: var(--text-muted)">—</span>
              </td>
              <td v-if="isGuildTab">{{ pick(row, ['secondaryName', 'SecondaryName', 'master', 'Master', 'leader', 'Leader', 'masterName', 'MasterName'], '—') }}</td>
              <td v-if="isGuildTab || isUnionTab" class="tabular">{{ formatNumber(pick(row, ['secondaryScore', 'SecondaryScore', 'members', 'Members', 'memberCount', 'MemberCount'], 0)) }}</td>
              <td class="tabular">{{ pick(row, ['level', 'Level', 'curLevel', 'CurLevel'], '—') }}</td>
              <td class="tabular" style="text-align: right; font-weight: 700; color: var(--gold-200)">
                {{ formatNumber(rowScore(row)) }}
              </td>
            </tr>
          </tbody>
        </table>
      </div>
      <div v-else class="empty-state">
        <Trophy :size="36" style="opacity: 0.4" />
        <h3>No Warriors Found</h3>
        <p>Try another tab or clear your search filter.</p>
      </div>
    </div>

    <!-- Pagination -->
    <div v-if="totalPages > 1" class="pagination">
      <button class="page-btn" :disabled="page <= 1" @click="goPage(page - 1)">Prev</button>
      <button
        v-for="p in visiblePages"
        :key="p"
        class="page-btn"
        :class="{ active: p === page }"
        @click="goPage(p)"
      >
        {{ p }}
      </button>
      <button class="page-btn" :disabled="page >= totalPages" @click="goPage(page + 1)">Next</button>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { Crown, RefreshCw, Search, Trophy } from 'lucide-vue-next'
import Character3DViewer from '@/components/Character3DViewer.vue'
import { api } from '@/api/client'
import {
  extractArray,
  extractTotal,
  formatNumber,
  getCharPortrait,
  getGuildCrestUrl,
  getHonorIcon,
  getJobIcon,
  getRaceIcon,
  getVipIcon,
  onImgFallback,
  pick
} from '@/utils/format'

const router = useRouter()
const { t } = useI18n()

const metricByCode: Record<string, string> = {
  itempoints: 'Item Points',
  level: 'Level',
  guild: 'Guild SP',
  union: 'Union SP',
  honor: 'Honor Points',
  job: 'Job Level',
  job_hunter: 'Job Level',
  job_thief: 'Job Level',
  unique: 'Unique Kills',
  pvp: 'PvP Kills',
  job_kills: 'Job Kills',
  survival: 'Kills'
}

const defaultTabs = [
  { key: 'itempoints', label: 'Players', metric: 'Item Points' },
  { key: 'level', label: 'Level', metric: 'Level' },
  { key: 'guild', label: 'Guilds', metric: 'Guild SP' },
  { key: 'union', label: 'Unions', metric: 'Union SP' },
  { key: 'honor', label: 'Honor', metric: 'Honor Points' },
  { key: 'job', label: 'Job', metric: 'Job Level' },
  { key: 'job_hunter', label: 'Hunters', metric: 'Job Level' },
  { key: 'job_thief', label: 'Thieves', metric: 'Job Level' },
  { key: 'unique', label: 'Uniques', metric: 'Unique Kills' },
  { key: 'pvp', label: 'PvP', metric: 'PvP Kills' },
  { key: 'job_kills', label: 'Job Kills', metric: 'Job Kills' },
  { key: 'survival', label: 'Survival', metric: 'Kills' }
]

const tabs = ref(defaultTabs)
const activeTab = ref('itempoints')
const search = ref('')
const page = ref(1)
const pageSize = 25
const rows = ref<any[]>([])
const total = ref(0)
const loading = ref(false)
let timer: number | null = null

const activeTabObj = computed(() => tabs.value.find((t) => t.key === activeTab.value) || tabs.value[0])
const isGuildTab = computed(() => activeTab.value.includes('guild'))
const isUnionTab = computed(() => activeTab.value.includes('union'))

const podiumRows = computed(() => rows.value.slice(0, 3))
const podiumOrder = computed(() => {
  const r = podiumRows.value
  const out: { rank: number; row: any }[] = []
  if (r[1]) out.push({ rank: 2, row: r[1] })
  if (r[0]) out.push({ rank: 1, row: r[0] })
  if (r[2]) out.push({ rank: 3, row: r[2] })
  return out
})

const podiumDetails = ref<Record<string, { modelId: number; items: Record<number, any> }>>({})

function mapPlayerItems(detail: any): Record<number, any> {
  const map: Record<number, any> = {}
  const equipRaw = pick<any>(detail, ['equipment', 'Equipment', 'items', 'Items', 'inventory', 'Inventory'], [])
  if (Array.isArray(equipRaw)) {
    for (const it of equipRaw) {
      const slot = Number(pick(it, ['slot', 'Slot'], -1))
      if (slot >= 0 && slot <= 12) map[slot] = it
    }
  } else if (equipRaw && typeof equipRaw === 'object') {
    for (const [k, v] of Object.entries(equipRaw)) {
      if (v) map[Number(k)] = v
    }
  }
  const avatarsRaw = pick<any[]>(detail, ['avatars', 'Avatars'], [])
  if (Array.isArray(avatarsRaw)) {
    for (const it of avatarsRaw) {
      const slot = Number(pick(it, ['slot', 'Slot'], -1))
      if (slot >= 0 && slot <= 4) map[slot + 13] = it
    }
  }
  const jobRaw = pick<any[]>(detail, ['jobEquipment', 'JobEquipment'], [])
  if (Array.isArray(jobRaw)) {
    for (const it of jobRaw) {
      const slot = Number(pick(it, ['slot', 'Slot'], -1))
      if (slot >= 0 && slot <= 11) map[slot + 20] = it
    }
  }
  return map
}

function podiumModelId(row: any): number {
  const name = rowName(row)
  const cached = podiumDetails.value[name]
  if (cached?.modelId) return cached.modelId
  return Number(pick(row, ['modelId', 'ModelId', 'refObjId', 'RefObjId', 'charModel', 'CharModel'], 14717)) || 14717
}

function podiumItems(row: any): Record<number, any> {
  const name = rowName(row)
  return podiumDetails.value[name]?.items || {}
}

async function loadPodiumDetails() {
  if (page.value !== 1 || search.value.trim() || isGuildTab.value || isUnionTab.value) return
  const missing = podiumRows.value
    .map((row) => rowName(row))
    .filter((name) => name && name !== 'Unknown' && !podiumDetails.value[name])
  if (!missing.length) return
  const results = await Promise.allSettled(missing.map((name) => api.playerDetail(name)))
  const next = { ...podiumDetails.value }
  for (let i = 0; i < missing.length; i++) {
    const r = results[i]
    if (r.status !== 'fulfilled') continue
    const detail = r.value?.data ?? r.value?.Data ?? r.value
    if (!detail) continue
    next[missing[i]] = {
      modelId: Number(pick(detail, ['modelId', 'ModelId', 'refObjId', 'RefObjId'], 14717)) || 14717,
      items: mapPlayerItems(detail)
    }
  }
  podiumDetails.value = next
}

const totalPages = computed(() => Math.max(1, Math.ceil(total.value / pageSize)))
const visiblePages = computed(() => {
  const start = Math.max(1, page.value - 2)
  const end = Math.min(totalPages.value, start + 4)
  const arr: number[] = []
  for (let i = start; i <= end; i++) arr.push(i)
  return arr
})

function rowName(row: any): string {
  return pick(row, ['name', 'Name', 'charName', 'CharName', 'guildName', 'GuildName', 'unionName', 'UnionName'], 'Unknown')
}
function rowScore(row: any): number {
  return Number(
    pick(
      row,
      ['points', 'Points', 'score', 'Score', 'itemPoints', 'ItemPoints', 'value', 'Value', 'kills', 'Kills', 'gold', 'Gold', 'level', 'Level'],
      0
    )
  )
}
function rankClass(n: number) {
  if (n === 1) return 'r1'
  if (n === 2) return 'r2'
  if (n === 3) return 'r3'
  return ''
}

function selectTab(key: string) {
  activeTab.value = key
  page.value = 1
  fetchData()
}
function goPage(p: number) {
  page.value = p
  fetchData()
}
function debouncedFetch() {
  if (timer) clearTimeout(timer)
  timer = window.setTimeout(() => {
    page.value = 1
    fetchData()
  }, 320)
}

function openRow(row: any) {
  const name = rowName(row)
  if (isGuildTab.value) {
    router.push(`/ranking/guild/${encodeURIComponent(name)}`)
  } else if (isUnionTab.value) {
    const id = pick(row, ['entityId', 'EntityId', 'id', 'Id', 'unionId', 'UnionId'], name)
    router.push(`/ranking/union/${encodeURIComponent(String(id))}`)
  } else {
    router.push(`/ranking/player/${encodeURIComponent(name)}`)
  }
}

async function fetchTabs() {
  try {
    const res = await api.rankingTabs()
    const list = extractArray(res)
    if (list.length) {
      tabs.value = list.map((t: any) => {
        const key = String(pick(t, ['code', 'Code', 'key', 'Key', 'slug', 'Slug', 'type', 'Type', 'id', 'Id'], 'itempoints'))
        return {
          key,
          label: String(pick(t, ['title', 'Title', 'label', 'Label', 'name', 'Name'], 'Tab')),
          metric: String(pick(t, ['metric', 'Metric', 'scoreLabel', 'ScoreLabel', 'pointsLabel', 'PointsLabel'], metricByCode[key.toLowerCase()] || 'Points'))
        }
      })
      if (!tabs.value.some((t) => t.key === activeTab.value)) {
        activeTab.value = tabs.value[0].key
      }
    }
  } catch {
    // keep default 12 tabs
  }
}

async function fetchData() {
  loading.value = true
  try {
    const res = await api.ranking({
      tab: activeTab.value,
      type: activeTab.value,
      page: page.value,
      pageSize,
      search: search.value.trim() || undefined
    })
    rows.value = extractArray(res)
    total.value = extractTotal(res, rows.value.length)
    loadPodiumDetails()
  } catch {
    rows.value = []
    total.value = 0
  } finally {
    loading.value = false
  }
}

onMounted(async () => {
  await fetchTabs()
  await fetchData()
})
</script>

<style scoped>
.tabs-bar {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 8px;
  margin-bottom: 22px;
}
.tab-pill {
  padding: 8px 16px;
  border-radius: 999px;
  border: 1px solid rgba(255, 255, 255, 0.12);
  background: rgba(11, 15, 26, 0.78);
  color: var(--text-secondary);
  font-family: var(--font-display);
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  cursor: pointer;
  transition: all 0.2s ease;
}
.tab-pill:hover { border-color: var(--gold-400); color: var(--gold-200); }
.tab-pill.active {
  background: linear-gradient(135deg, #f5d487, #d9a441);
  color: #0b0d14;
  border-color: #fff0c2;
  box-shadow: 0 6px 20px rgba(217, 164, 65, 0.35);
}

.rank-toolbar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 14px;
  padding: 14px 16px;
  flex-wrap: wrap;
}
.search-box { position: relative; flex: 1; min-width: 240px; }
.s-icon { position: absolute; left: 12px; top: 50%; transform: translateY(-50%); color: var(--text-muted); }
.s-input { padding-left: 38px; }
.toolbar-meta { display: flex; align-items: center; gap: 10px; }
.spin { animation: spin 0.9s linear infinite; }
@keyframes spin { to { transform: rotate(360deg); } }

/* Podium */
.podium-grid {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 18px;
  align-items: end;
  margin-top: 30px;
}
.podium-card {
  position: relative;
  padding: 28px 18px 22px;
  text-align: center;
  cursor: pointer;
  transition: transform 0.25s ease, box-shadow 0.25s ease;
}
.podium-card:hover { transform: translateY(-6px); }
.podium-card.rank-1 {
  padding-top: 38px;
  border-color: rgba(255, 209, 102, 0.72);
  box-shadow: 0 24px 60px rgba(0, 0, 0, 0.65), 0 0 38px rgba(217, 164, 65, 0.3);
}
.podium-card.rank-2 { border-color: rgba(203, 213, 225, 0.5); }
.podium-card.rank-3 { border-color: rgba(217, 119, 6, 0.5); }

.podium-crown {
  position: absolute;
  top: -18px;
  left: 50%;
  transform: translateX(-50%);
  color: #ffd166;
  filter: drop-shadow(0 0 12px rgba(255, 209, 102, 0.8));
}
.podium-medal {
  font-family: var(--font-display);
  font-size: 13px;
  font-weight: 800;
  color: var(--gold-200);
  margin-bottom: 10px;
}
.rank-2 .podium-medal { color: #e2e8f0; }
.rank-3 .podium-medal { color: #fdba74; }

.podium-avatar {
  width: 82px;
  height: 82px;
  margin: 0 auto 12px;
  border-radius: 50%;
  overflow: hidden;
  border: 2px solid var(--gold-400);
  background: #060910;
  box-shadow: 0 0 22px rgba(217, 164, 65, 0.25);
}
.rank-1 .podium-avatar { width: 98px; height: 98px; border-width: 3px; border-color: #ffd166; }
.podium-avatar img { width: 100%; height: 100%; object-fit: cover; }

.podium-stage-3d {
  position: relative;
  width: 100%;
  height: 240px;
  margin: 0 auto 8px;
}
.rank-1 .podium-stage-3d {
  height: 280px;
}
.podium-pedestal {
  position: absolute;
  bottom: 6px;
  left: 50%;
  transform: translateX(-50%);
  width: 130px;
  height: 24px;
  border-radius: 50%;
  background: radial-gradient(ellipse at center, rgba(255, 209, 102, 0.35), rgba(217, 164, 65, 0.08) 55%, transparent 75%);
  pointer-events: none;
}
.rank-2 .podium-pedestal {
  background: radial-gradient(ellipse at center, rgba(203, 213, 225, 0.3), rgba(148, 163, 184, 0.06) 55%, transparent 75%);
}
.rank-3 .podium-pedestal {
  background: radial-gradient(ellipse at center, rgba(217, 119, 6, 0.3), rgba(180, 83, 9, 0.06) 55%, transparent 75%);
}
@media (max-width: 900px) {
  .podium-stage-3d,
  .rank-1 .podium-stage-3d {
    height: 190px;
  }
}

.podium-name { margin: 0 0 6px; font-size: 17px; color: #fff6dc; }
.podium-sub {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  font-size: 12px;
  color: var(--text-secondary);
  margin-bottom: 10px;
}
.podium-score {
  font-family: var(--font-display);
  font-size: 20px;
  font-weight: 800;
  color: var(--gold-200);
}
.podium-score span {
  display: block;
  font-family: var(--font-sans);
  font-size: 10.5px;
  color: var(--text-muted);
  text-transform: uppercase;
  letter-spacing: 0.08em;
}

.rank-row { cursor: pointer; }
.rank-num { font-weight: 800; color: var(--text-secondary); }
.rank-num.r1 { color: #ffd166; }
.rank-num.r2 { color: #e2e8f0; }
.rank-num.r3 { color: #fb923c; }

.cell-hero { display: flex; align-items: center; gap: 11px; }
.row-avatar, .row-crest {
  width: 36px;
  height: 36px;
  border-radius: 7px;
  object-fit: cover;
  border: 1px solid rgba(217, 164, 65, 0.3);
  background: #060910;
}
.row-name-line { display: flex; align-items: center; gap: 6px; }
.row-name { font-weight: 700; color: #f4f1ea; }
.mini-icon { width: 20px; height: 20px; object-fit: contain; }
.badge-img { width: 18px; height: 18px; object-fit: contain; border-radius: 3px; }

@media (max-width: 780px) {
  .podium-grid { grid-template-columns: 1fr; }
  .podium-card.rank-1 { order: -1; }
}
</style>
