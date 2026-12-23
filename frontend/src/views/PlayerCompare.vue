<template>
  <div class="page-section container">
    <div class="page-header">
      <div class="page-eyebrow"><Swords :size="13" /> Versus Duel Inspector</div>
      <h1 class="page-title">Compare Warriors</h1>
      <p class="page-subtitle">Pit any two Veyra heroes head-to-head across Item Points, attributes, combat records, and slot-by-slot equipment.</p>
    </div>

    <!-- Pickers -->
    <div class="panel-ornate pickers-bar">
      <div class="picker-col">
        <label class="form-label">Challenger (Left)</label>
        <input v-model="leftInput" class="input" placeholder="Search character..." @input="onSearch('left')" @keyup.enter="runCompare" />
        <div v-if="leftSuggest.length" class="ac-drop">
          <button v-for="(s, i) in leftSuggest" :key="i" @click="selectPick('left', s)">
            <strong>{{ pick(s, ['name', 'Name', 'charName', 'CharName'], '') }}</strong>
            <span>Lv. {{ pick(s, ['level', 'Level'], '?') }}</span>
          </button>
        </div>
      </div>

      <div class="vs-badge font-display">VS</div>

      <div class="picker-col">
        <label class="form-label">Opponent (Right)</label>
        <input v-model="rightInput" class="input" placeholder="Search character..." @input="onSearch('right')" @keyup.enter="runCompare" />
        <div v-if="rightSuggest.length" class="ac-drop">
          <button v-for="(s, i) in rightSuggest" :key="i" @click="selectPick('right', s)">
            <strong>{{ pick(s, ['name', 'Name', 'charName', 'CharName'], '') }}</strong>
            <span>Lv. {{ pick(s, ['level', 'Level'], '?') }}</span>
          </button>
        </div>
      </div>

      <button class="btn btn-gold" :disabled="loading || !leftInput.trim() || !rightInput.trim()" @click="runCompare">
        <Swords :size="15" /> {{ loading ? 'Duelling...' : 'Compare' }}
      </button>
    </div>

    <!-- Duel Result -->
    <template v-if="leftPlayer && rightPlayer">
      <!-- Hero Versus Banner -->
      <div class="versus-heroes">
        <div class="panel-ornate vh-card" :class="{ winner: leftWins }">
          <Crown v-if="leftWins" :size="26" class="win-crown" />
          <img :src="getCharPortrait(modelOf(leftPlayer), true)" class="vh-img" alt="Left" @error="(e) => onImgFallback(e, getCharFallback(modelOf(leftPlayer)))" />
          <router-link :to="'/ranking/player/' + encodeURIComponent(nameOf(leftPlayer))" class="font-display text-gradient-gold vh-name">{{ nameOf(leftPlayer) }}</router-link>
          <div class="vh-meta">
            <img :src="getRaceIcon(pick(leftPlayer, ['race', 'Race']))" class="mini-race" alt="Race" />
            <span>Lv. {{ statOf(leftPlayer, ['level', 'Level', 'curLevel', 'CurLevel']) }}</span>
            <span class="badge badge-gold">{{ formatNumber(statOf(leftPlayer, ['itemPoints', 'ItemPoints'])) }} pts</span>
          </div>
        </div>

        <div class="vh-center">
          <div class="font-display text-gold" style="font-size: 28px; font-weight: 900">VS</div>
          <div class="duel-score tabular">
            <span :class="{ lead: leftWins }">{{ leftScore }}</span>
            <small>-</small>
            <span :class="{ lead: rightWins }">{{ rightScore }}</span>
          </div>
          <div style="font-size: 11px; color: var(--text-muted); text-transform: uppercase; letter-spacing: 0.1em">Categories Won</div>
        </div>

        <div class="panel-ornate vh-card" :class="{ winner: rightWins }">
          <Crown v-if="rightWins" :size="26" class="win-crown" />
          <img :src="getCharPortrait(modelOf(rightPlayer), true)" class="vh-img" alt="Right" @error="(e) => onImgFallback(e, getCharFallback(modelOf(rightPlayer)))" />
          <router-link :to="'/ranking/player/' + encodeURIComponent(nameOf(rightPlayer))" class="font-display text-gradient-gold vh-name">{{ nameOf(rightPlayer) }}</router-link>
          <div class="vh-meta">
            <img :src="getRaceIcon(pick(rightPlayer, ['race', 'Race']))" class="mini-race" alt="Race" />
            <span>Lv. {{ statOf(rightPlayer, ['level', 'Level', 'curLevel', 'CurLevel']) }}</span>
            <span class="badge badge-gold">{{ formatNumber(statOf(rightPlayer, ['itemPoints', 'ItemPoints'])) }} pts</span>
          </div>
        </div>
      </div>

      <!-- Stat Duel Bars -->
      <section class="panel-ornate" style="margin-top: 22px">
        <div class="panel-header"><h3 class="panel-title"><BarChart2 :size="15" /> Head-to-Head Metrics</h3></div>
        <div class="panel-body duel-rows">
          <div v-for="m in metricRows" :key="m.label" class="duel-row">
            <div class="dr-val left tabular" :class="{ win: m.l > m.r }">
              <Crown v-if="m.l > m.r" :size="12" class="text-gold" /> {{ formatNumber(m.l) }}
            </div>
            <div class="dr-mid">
              <div class="dr-lbl">{{ m.label }}</div>
              <div class="dr-track">
                <div class="dr-fill-l" :style="{ width: pct(m.l, m.r) + '%' }"></div>
                <div class="dr-fill-r" :style="{ width: (100 - pct(m.l, m.r)) + '%' }"></div>
              </div>
            </div>
            <div class="dr-val right tabular" :class="{ win: m.r > m.l }">
              {{ formatNumber(m.r) }} <Crown v-if="m.r > m.l" :size="12" class="text-gold" />
            </div>
          </div>
        </div>
      </section>

      <!-- Slot-by-Slot Equipment Comparison (0..12) -->
      <section class="panel-ornate" style="margin-top: 22px">
        <div class="panel-header">
          <h3 class="panel-title"><Shield :size="15" /> Slot-by-Slot Equipment (0–12)</h3>
          <span class="badge badge-gold">Hover or Click Item</span>
        </div>
        <div class="panel-body gear-cmp-list">
          <div v-for="slot in equipSlots" :key="slot.id" class="gc-row">
            <div
              class="gc-item left"
              :class="{ filled: Boolean(leftItems[slot.id]), [soxCls(leftItems[slot.id])]: true }"
              @mouseenter="(e) => showTip(leftItems[slot.id], e)"
              @mousemove="(e) => (tipPos = { x: e.clientX, y: e.clientY })"
              @mouseleave="hovered = null"
              @click="leftItems[slot.id] && (pinned = leftItems[slot.id])"
            >
              <template v-if="leftItems[slot.id]">
                <div class="gc-name">
                  {{ leftItems[slot.id].name }}
                  <span v-if="leftItems[slot.id].plus > 0" class="text-gold">+{{ leftItems[slot.id].plus }}</span>
                </div>
                <div class="gc-icon">
                  <img :src="leftItems[slot.id].icon" alt="Item" @error="(e) => onImgFallback(e)" />
                  <img v-if="soxCls(leftItems[slot.id]) !== 'sox-normal'" src="/assets/images/seal.gif" class="seal-ov" alt="SOX" />
                </div>
              </template>
              <span v-else class="gc-empty">Empty</span>
            </div>

            <div class="gc-slot-label font-display">{{ slot.label }}</div>

            <div
              class="gc-item right"
              :class="{ filled: Boolean(rightItems[slot.id]), [soxCls(rightItems[slot.id])]: true }"
              @mouseenter="(e) => showTip(rightItems[slot.id], e)"
              @mousemove="(e) => (tipPos = { x: e.clientX, y: e.clientY })"
              @mouseleave="hovered = null"
              @click="rightItems[slot.id] && (pinned = rightItems[slot.id])"
            >
              <template v-if="rightItems[slot.id]">
                <div class="gc-icon">
                  <img :src="rightItems[slot.id].icon" alt="Item" @error="(e) => onImgFallback(e)" />
                  <img v-if="soxCls(rightItems[slot.id]) !== 'sox-normal'" src="/assets/images/seal.gif" class="seal-ov" alt="SOX" />
                </div>
                <div class="gc-name">
                  {{ rightItems[slot.id].name }}
                  <span v-if="rightItems[slot.id].plus > 0" class="text-gold">+{{ rightItems[slot.id].plus }}</span>
                </div>
              </template>
              <span v-else class="gc-empty">Empty</span>
            </div>
          </div>
        </div>
      </section>
    </template>

    <div v-else class="panel-ornate empty-state" style="padding: 68px 20px">
      <Swords :size="44" style="opacity: 0.4" />
      <h3 class="font-display">Select Two Warriors to Duel</h3>
      <p>Search any two characters above or click <strong>Compare</strong> from any Player Profile page.</p>
    </div>

    <ItemTooltip v-if="hovered && !pinned" :item="hovered" :position="tipPos" />
    <ItemTooltip v-if="pinned" :item="pinned" :pinned="true" @close="pinned = null" />
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { BarChart2, Crown, Shield, Swords } from 'lucide-vue-next'
import ItemTooltip from '@/components/ItemTooltip.vue'
import { api } from '@/api/client'
import { useSiteStore } from '@/stores/site'
import {
  formatNumber,
  getCharFallback,
  getCharPortrait,
  getRaceIcon,
  getSoxBadgeInfo,
  normalizeItem,
  onImgFallback,
  pick
} from '@/utils/format'

const route = useRoute()
const router = useRouter()
const site = useSiteStore()

const leftInput = ref(String(route.query.left || ''))
const rightInput = ref(String(route.query.right || ''))
const leftSuggest = ref<any[]>([])
const rightSuggest = ref<any[]>([])
const leftPlayer = ref<any>(null)
const rightPlayer = ref<any>(null)
const loading = ref(false)
const hovered = ref<any>(null)
const pinned = ref<any>(null)
const tipPos = ref({ x: 0, y: 0 })

let sTimer: number | null = null

const equipSlots = [
  { id: 6, label: 'Weapon' }, { id: 7, label: 'Shield' }, { id: 0, label: 'Helm' },
  { id: 2, label: 'Shoulder' }, { id: 1, label: 'Chest' }, { id: 3, label: 'Gauntlets' },
  { id: 4, label: 'Pants' }, { id: 5, label: 'Boots' }, { id: 9, label: 'Earring' },
  { id: 10, label: 'Necklace' }, { id: 11, label: 'Ring L' }, { id: 12, label: 'Ring R' },
  { id: 8, label: 'Extra' }
]

function nameOf(p: any) { return pick(p, ['name', 'Name', 'charName', 'CharName'], 'Warrior') }
function modelOf(p: any) { return pick(p, ['modelId', 'ModelId', 'refObjId', 'RefObjId'], 14717) }
function statOf(p: any, keys: string[]) { return Number(pick(p, keys, 0)) }

function mapItems(p: any): Record<number, any> {
  const raw = pick<any>(p, ['items', 'Items', 'equipment', 'Equipment', 'inventory', 'Inventory'], {})
  const map: Record<number, any> = {}
  if (Array.isArray(raw)) {
    for (const it of raw) {
      const s = Number(pick(it, ['slot', 'Slot'], -1))
      if (s >= 0 && s <= 12) map[s] = normalizeItem(it)
    }
  } else if (raw && typeof raw === 'object') {
    for (const [k, v] of Object.entries(raw)) {
      const s = Number(k)
      if (v && s >= 0 && s <= 12) map[s] = normalizeItem(v)
    }
  }
  return map
}

const leftItems = computed(() => mapItems(leftPlayer.value))
const rightItems = computed(() => mapItems(rightPlayer.value))

const metricRows = computed(() => {
  if (!leftPlayer.value || !rightPlayer.value) return []
  return [
    { label: 'Item Points', l: statOf(leftPlayer.value, ['itemPoints', 'ItemPoints', 'itemScore', 'ItemScore']), r: statOf(rightPlayer.value, ['itemPoints', 'ItemPoints', 'itemScore', 'ItemScore']) },
    { label: 'Level', l: statOf(leftPlayer.value, ['level', 'Level', 'curLevel', 'CurLevel']), r: statOf(rightPlayer.value, ['level', 'Level', 'curLevel', 'CurLevel']) },
    { label: 'HP', l: statOf(leftPlayer.value, ['hp', 'Hp', 'maxHp', 'MaxHp']), r: statOf(rightPlayer.value, ['hp', 'Hp', 'maxHp', 'MaxHp']) },
    { label: 'MP', l: statOf(leftPlayer.value, ['mp', 'Mp', 'maxMp', 'MaxMp']), r: statOf(rightPlayer.value, ['mp', 'Mp', 'maxMp', 'MaxMp']) },
    { label: 'STR', l: statOf(leftPlayer.value, ['str', 'Str', 'strength', 'Strength']), r: statOf(rightPlayer.value, ['str', 'Str', 'strength', 'Strength']) },
    { label: 'INT', l: statOf(leftPlayer.value, ['int', 'Int', 'intellect', 'Intellect']), r: statOf(rightPlayer.value, ['int', 'Int', 'intellect', 'Intellect']) },
    { label: 'PvP Kills', l: statOf(leftPlayer.value, ['pvpKills', 'PvpKills', 'pvpKillsCount', 'PvpKillsCount', 'kills', 'Kills']), r: statOf(rightPlayer.value, ['pvpKills', 'PvpKills', 'pvpKillsCount', 'PvpKillsCount', 'kills', 'Kills']) },
    { label: 'Job Kills', l: statOf(leftPlayer.value, ['jobKillsCount', 'JobKillsCount', 'jobKills', 'JobKills']), r: statOf(rightPlayer.value, ['jobKillsCount', 'JobKillsCount', 'jobKills', 'JobKills']) },
    { label: 'Unique Kills', l: statOf(leftPlayer.value, ['uniqueKillsCount', 'UniqueKillsCount', 'uniqueKills', 'UniqueKills']), r: statOf(rightPlayer.value, ['uniqueKillsCount', 'UniqueKillsCount', 'uniqueKills', 'UniqueKills']) }
  ]
})

const leftScore = computed(() => metricRows.value.filter((m) => m.l > m.r).length)
const rightScore = computed(() => metricRows.value.filter((m) => m.r > m.l).length)
const leftWins = computed(() => leftScore.value > rightScore.value)
const rightWins = computed(() => rightScore.value > leftScore.value)

function pct(l: number, r: number) {
  const sum = l + r
  return sum > 0 ? Math.round((l / sum) * 100) : 50
}
function soxCls(item: any) { return item ? getSoxBadgeInfo(item.soxType).cls : '' }
function showTip(item: any, e: MouseEvent) {
  if (!item) return
  hovered.value = item.raw || item
  tipPos.value = { x: e.clientX, y: e.clientY }
}

function onSearch(side: 'left' | 'right') {
  if (sTimer) clearTimeout(sTimer)
  const q = (side === 'left' ? leftInput.value : rightInput.value).trim()
  if (q.length < 2) {
    if (side === 'left') leftSuggest.value = []
    else rightSuggest.value = []
    return
  }
  sTimer = window.setTimeout(async () => {
    try {
      const res = await api.quickSearch(q)
      const d = res?.data ?? res?.Data ?? res ?? {}
      const list = pick<any[]>(d, ['players', 'Players', 'characters', 'Characters'], []) || []
      if (side === 'left') leftSuggest.value = list.slice(0, 6)
      else rightSuggest.value = list.slice(0, 6)
    } catch {
      if (side === 'left') leftSuggest.value = []
      else rightSuggest.value = []
    }
  }, 240)
}

function selectPick(side: 'left' | 'right', row: any) {
  const nm = pick(row, ['name', 'Name', 'charName', 'CharName'], '')
  if (side === 'left') { leftInput.value = nm; leftSuggest.value = [] }
  else { rightInput.value = nm; rightSuggest.value = [] }
}

async function runCompare() {
  const l = leftInput.value.trim()
  const r = rightInput.value.trim()
  if (!l || !r) return
  leftSuggest.value = []
  rightSuggest.value = []
  loading.value = true
  router.replace({ path: '/compare', query: { left: l, right: r } })
  try {
    const res = await api.comparePlayers(l, r)
    const d = res?.data ?? res?.Data ?? res ?? {}
    leftPlayer.value = pick(d, ['left', 'Left', 'player1', 'Player1'], null)
    rightPlayer.value = pick(d, ['right', 'Right', 'player2', 'Player2'], null)
    if (!leftPlayer.value || !rightPlayer.value) {
      site.notify('One or both characters could not be loaded.', 'warning')
    }
  } catch (err: any) {
    // Graceful fallback to individual playerDetail calls
    const [lr, rr] = await Promise.allSettled([api.playerDetail(l), api.playerDetail(r)])
    leftPlayer.value = lr.status === 'fulfilled' ? (lr.value?.data ?? lr.value?.Data ?? lr.value) : null
    rightPlayer.value = rr.status === 'fulfilled' ? (rr.value?.data ?? rr.value?.Data ?? rr.value) : null
    if (!leftPlayer.value || !rightPlayer.value) {
      site.notify(err.message || 'Comparison failed.', 'error')
    }
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  if (leftInput.value && rightInput.value) runCompare()
})
</script>

<style scoped>
.pickers-bar {
  padding: 20px;
  display: grid;
  grid-template-columns: 1fr auto 1fr auto;
  gap: 14px;
  align-items: end;
  margin-bottom: 24px;
  overflow: visible;
}
.picker-col { position: relative; }
.vs-badge {
  font-size: 20px;
  font-weight: 900;
  color: var(--gold-200);
  padding-bottom: 8px;
}
.ac-drop {
  position: absolute;
  top: 100%;
  left: 0;
  right: 0;
  z-index: 30;
  background: #0b0f1a;
  border: 1px solid var(--border-gold);
  border-radius: 7px;
  margin-top: 4px;
  overflow: hidden;
  box-shadow: 0 18px 40px rgba(0,0,0,0.8);
}
.ac-drop button {
  width: 100%;
  display: flex;
  justify-content: space-between;
  padding: 9px 12px;
  border: 0;
  background: transparent;
  cursor: pointer;
  font-size: 13px;
  border-bottom: 1px solid rgba(255,255,255,0.05);
}
.ac-drop button:hover { background: rgba(217,164,65,0.16); }
.ac-drop span { color: var(--text-muted); font-size: 12px; }

.versus-heroes {
  display: grid;
  grid-template-columns: 1fr 160px 1fr;
  gap: 18px;
  align-items: center;
}
.vh-card {
  position: relative;
  padding: 24px 18px;
  text-align: center;
}
.vh-card.winner {
  border-color: rgba(255,209,102,0.75);
  box-shadow: 0 0 34px rgba(217,164,65,0.28);
}
.win-crown { position: absolute; top: -15px; left: 50%; transform: translateX(-50%); color: #ffd166; filter: drop-shadow(0 0 10px rgba(255,209,102,0.8)); }
.vh-img { height: 150px; object-fit: contain; margin: 0 auto 10px; }
.vh-name { font-size: 22px; font-weight: 800; display: block; }
.vh-meta { display: inline-flex; align-items: center; gap: 8px; margin-top: 8px; font-size: 13px; color: var(--text-secondary); flex-wrap: wrap; justify-content: center; }
.mini-race { width: 20px; height: 20px; object-fit: contain; }

.vh-center { text-align: center; }
.duel-score { font-family: var(--font-display); font-size: 32px; font-weight: 800; color: var(--text-secondary); }
.duel-score .lead { color: #ffd166; }
.duel-score small { margin: 0 6px; opacity: 0.5; }

.duel-rows { display: flex; flex-direction: column; gap: 13px; }
.duel-row { display: grid; grid-template-columns: 110px 1fr 110px; gap: 14px; align-items: center; }
.dr-val { font-size: 14px; font-weight: 700; display: inline-flex; align-items: center; gap: 5px; color: var(--text-secondary); }
.dr-val.left { justify-content: flex-end; }
.dr-val.win { color: #ffd166; }
.dr-lbl { text-align: center; font-size: 11px; text-transform: uppercase; letter-spacing: 0.1em; color: var(--text-muted); margin-bottom: 5px; }
.dr-track { display: flex; height: 9px; border-radius: 99px; overflow: hidden; background: rgba(255,255,255,0.06); }
.dr-fill-l { background: linear-gradient(90deg, #b07f28, #f5d487); }
.dr-fill-r { background: linear-gradient(90deg, #0284c7, #4cc9f0); }

.gear-cmp-list { display: flex; flex-direction: column; gap: 8px; }
.gc-row { display: grid; grid-template-columns: 1fr 100px 1fr; gap: 12px; align-items: center; }
.gc-slot-label { text-align: center; font-size: 11px; letter-spacing: 0.1em; text-transform: uppercase; color: var(--gold-200); }
.gc-item {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 8px 11px;
  border-radius: 8px;
  background: rgba(255,255,255,0.025);
  border: 1px solid rgba(255,255,255,0.06);
  min-height: 52px;
}
.gc-item.left { justify-content: flex-end; text-align: right; }
.gc-item.filled { cursor: pointer; }
.gc-item.filled:hover { border-color: var(--gold-200); }
.gc-item.sox-star { border-color: rgba(76,201,240,0.45); }
.gc-item.sox-moon { border-color: rgba(199,125,255,0.5); }
.gc-item.sox-sun { border-color: rgba(255,209,102,0.55); }
.gc-icon { position: relative; width: 36px; height: 36px; border-radius: 6px; background: #060910; overflow: hidden; flex-shrink: 0; display: flex; align-items: center; justify-content: center; }
.gc-icon img { width: 32px; height: 32px; object-fit: contain; }
.gc-icon .seal-ov { position: absolute; inset: 0; width: 100%; height: 100%; mix-blend-mode: screen; }
.gc-name { font-size: 12.5px; font-weight: 600; color: #f4f1ea; }
.gc-empty { font-size: 12px; color: var(--text-muted); font-style: italic; }

@media (max-width: 860px) {
  .pickers-bar { grid-template-columns: 1fr; }
  .vs-badge { text-align: center; padding: 0; }
  .versus-heroes { grid-template-columns: 1fr; }
  .gc-row { grid-template-columns: 1fr; gap: 5px; }
  .gc-item.left { justify-content: flex-start; flex-direction: row-reverse; text-align: left; }
}
</style>
