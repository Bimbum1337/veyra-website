<template>
  <div class="page-section container">
    <div class="page-header">
      <div class="page-eyebrow"><Skull :size="13" /> {{ t('veyra.uniques.eyebrow') }}</div>
      <h1 class="page-title">{{ t('veyra.uniques.title') }}</h1>
      <p class="page-subtitle">{{ t('veyra.uniques.subtitle') }}</p>
    </div>

    <div class="ub-toolbar">
      <div class="ub-stats">
        <span class="badge badge-gold tabular"><Skull :size="12" /> {{ uniques.length }} {{ t('veyra.uniques.trackedBosses') }}</span>
        <span class="badge badge-crimson tabular"><Flame :size="12" /> {{ formatNumber(totalKills) }} {{ t('veyra.uniques.totalSlays') }}</span>
      </div>
      <button class="btn btn-obsidian btn-sm" @click="loadAll" :disabled="loading">
        <RefreshCw :size="13" :class="{ spin: loading }" /> {{ t('veyra.uniques.refresh') }}
      </button>
    </div>

    <!-- Top Unique Hunters Podium -->
    <section v-if="podiumOrder.length" class="hunters-section">
      <h2 class="sec-heading font-display text-gradient-gold"><Crown :size="18" /> {{ t('veyra.uniques.topHunters') }}</h2>
      <div class="podium-grid">
        <div
          v-for="slot in podiumOrder"
          :key="slot.rank"
          class="panel-ornate podium-card"
          :class="'rank-' + slot.rank"
          @click="openPlayer(hunterName(slot.row))"
        >
          <div v-if="slot.rank === 1" class="podium-crown"><Crown :size="28" /></div>
          <div class="podium-rank">#{{ slot.rank }}</div>
          <div class="podium-avatar">
            <img
              :src="getCharPortrait(pick(slot.row, ['modelId', 'ModelId', 'refObjId', 'RefObjId'], 14717), false)"
              alt="Hunter"
              @error="(e) => onImgFallback(e, '/assets/images/chars/14717.png')"
            />
          </div>
          <div class="podium-name font-display">{{ hunterName(slot.row) }}</div>
          <div class="podium-score tabular">
            {{ formatNumber(hunterScore(slot.row)) }}
            <span>{{ pick(slot.row, ['points', 'Points']) ? 'Points' : 'Kills' }}</span>
          </div>
        </div>
      </div>
    </section>

    <!-- Unique Boss Cards Grid -->
    <section style="margin-top: 32px">
      <h2 class="sec-heading font-display text-gold"><Crosshair :size="17" /> {{ t('veyra.uniques.rosterTitle') }}</h2>
      <div v-if="loading" class="boss-grid">
        <div v-for="i in 9" :key="i" class="skeleton" style="height: 215px"></div>
      </div>
      <div v-else-if="uniques.length" class="boss-grid">
        <article v-for="(u, i) in uniques" :key="i" class="panel-ornate boss-card">
          <div class="boss-banner">
            <img
              :src="bossIcon(u)"
              alt=""
              aria-hidden="true"
              class="boss-bg-blur"
              @error="(e) => onImgFallback(e, '/assets/veyra/veyra_icon_emblem.jpg')"
            />
            <div class="boss-overlay"></div>
            <div class="boss-medallion">
              <img
                :src="bossIcon(u)"
                :alt="bossName(u)"
                class="boss-portrait"
                @error="(e) => onImgFallback(e, '/assets/veyra/veyra_icon_emblem.jpg')"
              />
            </div>
            <span class="badge badge-gold boss-lvl">Lv. {{ pick(u, ['level', 'Level', 'mobLevel', 'MobLevel'], '?') }}</span>
            <span class="badge badge-crimson boss-kills tabular">{{ formatNumber(pick(u, ['killCount', 'KillCount', 'kills', 'Kills', 'totalKills', 'TotalKills'], 0)) }} slays</span>
          </div>
          <div class="boss-body">
            <h3 class="font-display text-gradient-gold boss-name">{{ bossName(u) }}</h3>
            <div class="boss-meta">
              <div class="bm-row">
                <span>{{ t('veyra.uniques.lastSlayer') }}</span>
                <router-link
                  v-if="lastKiller(u)"
                  :to="'/ranking/player/' + encodeURIComponent(lastKiller(u))"
                  class="text-gold bm-link"
                >
                  {{ lastKiller(u) }}
                </router-link>
                <strong v-else style="color: var(--text-muted)">{{ t('veyra.uniques.unclaimed') }}</strong>
              </div>
              <div class="bm-row">
                <span>{{ t('veyra.uniques.lastSlain') }}</span>
                <strong class="tabular">{{ lastSlainTime(u) ? timeAgo(lastSlainTime(u)) : t('veyra.uniques.awaiting') }}</strong>
              </div>
              <div v-if="lastSlainTime(u)" class="bm-row sub">
                <span>Timestamp</span>
                <span>{{ formatDateTime(lastSlainTime(u)) }}</span>
              </div>
            </div>
          </div>
        </article>
      </div>
      <div v-else class="panel-ornate empty-state" style="padding: 58px">
        <Skull :size="40" style="opacity: 0.4" />
        <h3>No Unique Records Yet</h3>
        <p>World boss kill telemetry will appear here as warriors conquer Veyra's uniques.</p>
      </div>
    </section>

    <!-- Bottom Split: Leaderboard + Live Kill Feed -->
    <div class="ub-bottom" style="margin-top: 30px">
      <section class="panel-ornate">
        <div class="panel-header"><h3 class="panel-title"><Trophy :size="15" /> {{ t('veyra.uniques.leaderboard') }}</h3></div>
        <div class="table-wrap">
          <table class="mmo-table">
            <thead><tr><th style="width: 56px">#</th><th>Warrior</th><th style="text-align: right">Kills</th><th style="text-align: right">Points</th></tr></thead>
            <tbody>
              <tr
                v-for="(h, idx) in topHunters"
                :key="idx"
                style="cursor: pointer"
                @click="openPlayer(hunterName(h))"
              >
                <td class="tabular">#{{ idx + 1 }}</td>
                <td style="font-weight: 700; color: #f4f1ea">{{ hunterName(h) }}</td>
                <td class="tabular" style="text-align: right">{{ formatNumber(pick(h, ['kills', 'Kills', 'killCount', 'KillCount'], 0)) }}</td>
                <td class="tabular text-gold" style="text-align: right; font-weight: 700">{{ formatNumber(hunterScore(h)) }}</td>
              </tr>
              <tr v-if="!topHunters.length"><td colspan="4" style="text-align: center; padding: 26px; color: var(--text-muted)">{{ t('veyra.uniques.noHunters') }}</td></tr>
            </tbody>
          </table>
        </div>
      </section>

      <section class="panel-ornate">
        <div class="panel-header">
          <h3 class="panel-title"><Flame :size="15" /> {{ t('veyra.uniques.recentKills') }}</h3>
          <span class="badge badge-crimson" style="font-size: 9.5px">LIVE</span>
        </div>
        <div class="panel-body feed-box">
          <div v-if="recentKills.length" class="feed-list">
            <div v-for="(k, idx) in recentKills" :key="idx" class="feed-row">
              <img
                :src="bossIcon(k)"
                class="feed-icon"
                alt="Unique"
                @error="(e) => onImgFallback(e, '/assets/veyra/veyra_icon_emblem.jpg')"
              />
              <div class="feed-text">
                <router-link :to="'/ranking/player/' + encodeURIComponent(lastKiller(k) || 'Unknown')" class="text-gold" style="font-weight: 700">
                  {{ lastKiller(k) || 'Unknown' }}
                </router-link>
                <span style="color: var(--text-muted); margin: 0 5px">slayed</span>
                <strong>{{ bossName(k) }}</strong>
              </div>
              <span class="feed-time">{{ timeAgo(lastSlainTime(k)) }}</span>
            </div>
          </div>
          <div v-else class="empty-state" style="padding: 36px 12px">{{ t('veyra.uniques.noRecentKills') }}</div>
        </div>
      </section>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { Crosshair, Crown, Flame, RefreshCw, Skull, Trophy } from 'lucide-vue-next'
import { api } from '@/api/client'
import {
  extractArray,
  formatDateTime,
  formatNumber,
  getCharPortrait,
  getUniqueIcon,
  onImgFallback,
  pick,
  timeAgo
} from '@/utils/format'

const router = useRouter()
const { t } = useI18n()
const loading = ref(true)
const uniques = ref<any[]>([])
const topHunters = ref<any[]>([])
const recentKills = ref<any[]>([])

const totalKills = computed(() =>
  uniques.value.reduce((sum, u) => sum + Number(pick(u, ['killCount', 'KillCount', 'kills', 'Kills', 'totalKills', 'TotalKills'], 0)), 0)
)

const podiumOrder = computed(() => {
  const h = topHunters.value.slice(0, 3)
  const out: { rank: number; row: any }[] = []
  if (h[1]) out.push({ rank: 2, row: h[1] })
  if (h[0]) out.push({ rank: 1, row: h[0] })
  if (h[2]) out.push({ rank: 3, row: h[2] })
  return out
})

function bossName(u: any): string {
  return pick(u, ['name', 'Name', 'targetName', 'TargetName', 'uniqueName', 'UniqueName', 'monsterName', 'MonsterName', 'codeName', 'CodeName'], 'Unique Boss')
}
function bossIcon(u: any): string {
  const explicit = pick<string>(u, ['portraitUrl', 'PortraitUrl', 'icon', 'Icon', 'image', 'Image'], '')
  if (explicit) return explicit
  const code = pick<string>(u, ['codeName', 'CodeName', 'uniqueCodeName', 'UniqueCodeName', 'monsterCode', 'MonsterCode', 'targetName', 'TargetName', 'name', 'Name'], '')
  if (code) return getUniqueIcon(code)
  return '/assets/veyra/veyra_icon_emblem.jpg'
}
function lastKiller(u: any): string {
  return pick(u, ['lastKiller', 'LastKiller', 'killerName', 'KillerName', 'killer', 'Killer', 'charName', 'CharName', 'playerName', 'PlayerName'], '')
}
function lastSlainTime(u: any): string {
  return pick(u, ['lastKillAtUtc', 'LastKillAtUtc', 'atUtc', 'AtUtc', 'lastKilledAt', 'LastKilledAt', 'lastSlain', 'LastSlain', 'killedAt', 'KilledAt', 'time', 'Time', 'date', 'Date'], '')
}
function hunterName(h: any): string {
  return pick(h, ['name', 'Name', 'charName', 'CharName', 'killer', 'Killer'], 'Warrior')
}
function hunterScore(h: any): number {
  return Number(pick(h, ['points', 'Points', 'score', 'Score', 'kills', 'Kills', 'killCount', 'KillCount'], 0))
}
function openPlayer(name: string) {
  if (name) router.push('/ranking/player/' + encodeURIComponent(name))
}

async function loadAll() {
  loading.value = true
  const [boardRes, histRes] = await Promise.allSettled([
    api.uniquesBoard(),
    api.uniqueHistory({ pageSize: 15 })
  ])
  if (boardRes.status === 'fulfilled') {
    const d = boardRes.value?.data ?? boardRes.value?.Data ?? boardRes.value ?? {}
    uniques.value = pick<any[]>(d, ['uniques', 'Uniques', 'bosses', 'Bosses'], []) || []
    topHunters.value = pick<any[]>(d, ['topHunters', 'TopHunters', 'hunters', 'Hunters', 'leaderboard', 'Leaderboard'], []) || []
  }
  if (histRes.status === 'fulfilled') {
    recentKills.value = extractArray(histRes.value)
  }
  loading.value = false
}

onMounted(loadAll)
</script>

<style scoped>
.ub-toolbar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 12px;
  flex-wrap: wrap;
  margin-bottom: 24px;
}
.ub-stats { display: flex; flex-wrap: wrap; gap: 8px; }
.spin { animation: spin 0.9s linear infinite; }
@keyframes spin { to { transform: rotate(360deg); } }

.sec-heading {
  display: flex;
  align-items: center;
  gap: 9px;
  font-size: 18px;
  letter-spacing: 0.1em;
  text-transform: uppercase;
  margin: 0 0 18px;
}

.podium-grid {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 18px;
  align-items: end;
}
.podium-card {
  position: relative;
  text-align: center;
  padding: 26px 16px 20px;
  cursor: pointer;
  transition: transform 0.22s ease;
}
.podium-card:hover { transform: translateY(-5px); }
.podium-card.rank-1 {
  padding-top: 38px;
  border-color: rgba(255, 209, 102, 0.72);
  box-shadow: 0 24px 55px rgba(0,0,0,0.65), 0 0 36px rgba(217,164,65,0.28);
}
.podium-crown {
  position: absolute;
  top: -17px;
  left: 50%;
  transform: translateX(-50%);
  color: #ffd166;
  filter: drop-shadow(0 0 12px rgba(255,209,102,0.8));
}
.podium-rank { font-family: var(--font-display); font-weight: 800; color: var(--gold-200); margin-bottom: 8px; }
.podium-avatar {
  width: 78px;
  height: 78px;
  border-radius: 50%;
  margin: 0 auto 10px;
  overflow: hidden;
  border: 2px solid var(--gold-400);
  background: #060910;
}
.rank-1 .podium-avatar { width: 94px; height: 94px; border-width: 3px; border-color: #ffd166; }
.podium-avatar img { width: 100%; height: 100%; object-fit: cover; }
.podium-name { font-size: 16px; color: #fff6dc; margin-bottom: 6px; }
.podium-score { font-family: var(--font-display); font-size: 19px; font-weight: 800; color: var(--gold-200); }
.podium-score span { display: block; font-family: var(--font-sans); font-size: 10px; color: var(--text-muted); text-transform: uppercase; }

.boss-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(290px, 1fr));
  gap: 18px;
}
.boss-card { overflow: hidden; transition: transform 0.22s ease, border-color 0.22s ease; }
.boss-card:hover { transform: translateY(-4px); border-color: var(--gold-200); }
.boss-banner {
  position: relative;
  height: 158px;
  background: #060910;
  overflow: hidden;
  display: flex;
  align-items: center;
  justify-content: center;
}
.boss-bg-blur {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  object-fit: cover;
  filter: blur(18px) saturate(1.25) brightness(0.38);
  transform: scale(1.3);
  pointer-events: none;
}
.boss-overlay {
  position: absolute;
  inset: 0;
  background: radial-gradient(circle at 50% 48%, rgba(217, 164, 65, 0.16), rgba(6, 9, 16, 0.88) 78%);
}
.boss-medallion {
  position: relative;
  z-index: 2;
  width: 118px;
  height: 118px;
  border-radius: 50%;
  border: 2px solid rgba(245, 212, 135, 0.72);
  box-shadow: 0 10px 28px rgba(0, 0, 0, 0.75), 0 0 22px rgba(217, 164, 65, 0.28);
  overflow: hidden;
  background: #060910;
}
.boss-portrait {
  width: 100%;
  height: 100%;
  object-fit: cover;
  transition: transform 0.35s ease;
}
.boss-card:hover .boss-portrait { transform: scale(1.06); }
.boss-lvl { position: absolute; top: 10px; left: 10px; z-index: 3; }
.boss-kills { position: absolute; top: 10px; right: 10px; z-index: 3; }
.boss-body { padding: 15px 16px 17px; }
.boss-name { margin: 0 0 11px; font-size: 18px; }
.boss-meta { display: flex; flex-direction: column; gap: 6px; }
.bm-row { display: flex; justify-content: space-between; font-size: 12.5px; color: var(--text-secondary); }
.bm-row.sub { font-size: 11px; color: var(--text-muted); }
.bm-link { font-weight: 700; }
.bm-link:hover { text-decoration: underline; }

.ub-bottom { display: grid; grid-template-columns: 1fr 1.1fr; gap: 20px; }
.feed-box { max-height: 360px; overflow-y: auto; }
.feed-list { display: flex; flex-direction: column; gap: 8px; }
.feed-row {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 9px 11px;
  border-radius: 8px;
  background: rgba(255,255,255,0.03);
  border-left: 3px solid #ef4444;
}
.feed-icon { width: 34px; height: 34px; border-radius: 6px; object-fit: cover; flex-shrink: 0; }
.feed-text { flex: 1; min-width: 0; font-size: 13px; }
.feed-time { font-size: 11px; color: var(--text-muted); white-space: nowrap; }

@media (max-width: 860px) {
  .podium-grid, .ub-bottom { grid-template-columns: 1fr; }
  .podium-card.rank-1 { order: -1; }
}
</style>
