<template>
  <div class="page-section container">
    <div class="page-header">
      <div class="page-eyebrow"><Radio :size="13" /> War Room Command Center</div>
      <h1 class="page-title">Live Activity Feed</h1>
      <p class="page-subtitle">Auto-refreshing telemetry stream across SOX drops, Unique slays, PvP clashes, Job battles, global shouts, and upcoming events.</p>
    </div>

    <!-- Controls Bar -->
    <div class="panel-ornate lf-toolbar">
      <div class="lf-chips">
        <button
          v-for="f in filterDefs"
          :key="f.key"
          class="chip"
          :class="{ active: activeFilter === f.key }"
          @click="activeFilter = f.key"
        >
          {{ f.label }}
        </button>
      </div>
      <div class="lf-controls">
        <span class="badge" :class="autoRefresh ? 'badge-online' : 'badge-offline'">
          <span class="pulse-dot" :class="autoRefresh ? 'online' : 'offline'"></span>
          {{ autoRefresh ? `Sync in ${countdown}s` : 'Paused' }}
        </span>
        <button class="btn btn-obsidian btn-sm" @click="toggleAuto">
          <Pause v-if="autoRefresh" :size="13" />
          <Play v-else :size="13" />
          {{ autoRefresh ? 'Pause' : 'Resume' }}
        </button>
        <button class="btn btn-gold btn-sm" @click="fetchAll" :disabled="loading">
          <RefreshCw :size="13" :class="{ spin: loading }" /> Sync Now
        </button>
      </div>
    </div>

    <!-- Multi-Stream Grid -->
    <div class="war-grid">
      <!-- SOX Drops -->
      <section v-show="show('sox')" class="panel-ornate stream-panel">
        <div class="panel-header">
          <h3 class="panel-title"><Gem :size="15" /> SOX Drops</h3>
          <span class="badge badge-violet">{{ sox.length }}</span>
        </div>
        <div class="panel-body sp-body">
          <div
            v-for="(s, i) in sox"
            :key="i"
            class="lf-row sox"
            @mouseenter="(e) => { hovered = s; tipPos = { x: e.clientX, y: e.clientY } }"
            @mousemove="(e) => (tipPos = { x: e.clientX, y: e.clientY })"
            @mouseleave="hovered = null"
            @click="pinned = s"
          >
            <div class="sox-frame">
              <img :src="pick(s, ['itemIconUrl', 'ItemIconUrl', 'iconUrl', 'IconUrl', 'icon', 'Icon'], '/assets/images/slot.png')" alt="SOX" @error="(e) => onImgFallback(e)" />
              <img src="/assets/images/seal.gif" class="seal-ov" alt="Seal" />
            </div>
            <div class="lf-text">
              <strong style="color: #e2b8ff">{{ pick(s, ['itemName', 'ItemName', 'name', 'Name'], 'SOX Item') }}</strong>
              <span v-if="Number(pick(s, ['plus', 'Plus', 'optLevel', 'OptLevel'], 0)) > 0" class="text-gold"> +{{ pick(s, ['plus', 'Plus', 'optLevel', 'OptLevel']) }}</span>
              <div class="lf-sub">by {{ pick(s, ['charName', 'CharName', 'owner', 'Owner', 'playerName', 'PlayerName'], 'Unknown') }}</div>
            </div>
            <span class="lf-time">{{ timeAgo(pick(s, ['atUtc', 'AtUtc', 'time', 'Time', 'createdAt', 'CreatedAt', 'date', 'Date'])) }}</span>
          </div>
          <div v-if="!sox.length" class="mini-empty">No SOX drops recorded yet.</div>
        </div>
      </section>

      <!-- Unique Kills -->
      <section v-show="show('unique')" class="panel-ornate stream-panel">
        <div class="panel-header">
          <h3 class="panel-title"><Skull :size="15" /> Unique Kills</h3>
          <span class="badge badge-crimson">{{ uniques.length }}</span>
        </div>
        <div class="panel-body sp-body">
          <div v-for="(u, i) in uniques" :key="i" class="lf-row unique">
            <img :src="getUniqueIcon(pick(u, ['uniqueCodeName', 'UniqueCodeName', 'codeName', 'CodeName', 'targetName', 'TargetName', 'uniqueName', 'UniqueName']))" class="u-ico" alt="Unique" @error="(e) => onImgFallback(e, '/assets/veyra/veyra_icon_emblem.jpg')" />
            <div class="lf-text">
              <router-link :to="'/ranking/player/' + encodeURIComponent(pick(u, ['killerName', 'KillerName', 'killer', 'Killer', 'charName', 'CharName'], ''))" class="text-gold" style="font-weight: 700">
                {{ pick(u, ['killerName', 'KillerName', 'killer', 'Killer', 'charName', 'CharName'], 'Unknown') }}
              </router-link>
              <div class="lf-sub">slayed {{ pick(u, ['targetName', 'TargetName', 'uniqueName', 'UniqueName', 'monsterName', 'MonsterName'], 'Unique') }}</div>
            </div>
            <span class="lf-time">{{ timeAgo(pick(u, ['atUtc', 'AtUtc', 'killedAt', 'KilledAt', 'time', 'Time', 'date', 'Date'])) }}</span>
          </div>
          <div v-if="!uniques.length" class="mini-empty">No unique kills recorded yet.</div>
        </div>
      </section>

      <!-- PvP Kills -->
      <section v-show="show('pvp')" class="panel-ornate stream-panel">
        <div class="panel-header">
          <h3 class="panel-title"><Swords :size="15" /> PvP Kills</h3>
          <span class="badge badge-cyan">{{ pvp.length }}</span>
        </div>
        <div class="panel-body sp-body">
          <div v-for="(k, i) in pvp" :key="i" class="lf-row pvp">
            <div class="lf-text">
              <strong class="text-gold">{{ pick(k, ['killerName', 'KillerName', 'killer', 'Killer'], 'Unknown') }}</strong>
              <span style="color: var(--text-muted)"> defeated </span>
              <strong>{{ pick(k, ['killedName', 'KilledName', 'victim', 'Victim', 'victimName', 'VictimName', 'targetName', 'TargetName'], 'Unknown') }}</strong>
            </div>
            <span class="lf-time">{{ timeAgo(pick(k, ['atUtc', 'AtUtc', 'time', 'Time', 'killedAt', 'KilledAt', 'date', 'Date'])) }}</span>
          </div>
          <div v-if="!pvp.length" class="mini-empty">No PvP kills yet.</div>
        </div>
      </section>

      <!-- Job Kills -->
      <section v-show="show('job')" class="panel-ornate stream-panel">
        <div class="panel-header">
          <h3 class="panel-title"><Shield :size="15" /> Job Battles</h3>
          <span class="badge badge-gold">{{ job.length }}</span>
        </div>
        <div class="panel-body sp-body">
          <div v-for="(k, i) in job" :key="i" class="lf-row job">
            <div class="lf-text">
              <strong class="text-gold">{{ pick(k, ['killerName', 'KillerName', 'killer', 'Killer'], 'Unknown') }}</strong>
              <span style="color: var(--text-muted)"> ambushed </span>
              <strong>{{ pick(k, ['killedName', 'KilledName', 'victim', 'Victim', 'victimName', 'VictimName', 'targetName', 'TargetName'], 'Unknown') }}</strong>
            </div>
            <span class="lf-time">{{ timeAgo(pick(k, ['atUtc', 'AtUtc', 'time', 'Time', 'killedAt', 'KilledAt', 'date', 'Date'])) }}</span>
          </div>
          <div v-if="!job.length" class="mini-empty">No Job kills yet.</div>
        </div>
      </section>

      <!-- Globals -->
      <section v-show="show('global')" class="panel-ornate stream-panel">
        <div class="panel-header">
          <h3 class="panel-title"><MessageSquare :size="15" /> Global Shouts</h3>
          <span class="badge badge-gold">{{ globals.length }}</span>
        </div>
        <div class="panel-body sp-body">
          <div v-for="(g, i) in globals" :key="i" class="lf-row global">
            <div class="lf-text">
              <strong class="text-gold">{{ pick(g, ['charName', 'CharName', 'sender', 'Sender', 'name', 'Name'], 'Warrior') }}:</strong>
              <span style="margin-left: 5px; color: #fde68a">{{ pick(g, ['message', 'Message', 'text', 'Text', 'comment', 'Comment'], '') }}</span>
            </div>
            <span class="lf-time">{{ timeAgo(pick(g, ['atUtc', 'AtUtc', 'time', 'Time', 'createdAt', 'CreatedAt', 'date', 'Date'])) }}</span>
          </div>
          <div v-if="!globals.length" class="mini-empty">No global messages yet.</div>
        </div>
      </section>

      <!-- Event Schedule -->
      <section v-show="show('events')" class="panel-ornate stream-panel">
        <div class="panel-header">
          <h3 class="panel-title"><CalendarClock :size="15" /> Event Schedule</h3>
          <span class="badge badge-cyan">{{ events.length }}</span>
        </div>
        <div class="panel-body sp-body">
          <div v-for="(ev, i) in events" :key="i" class="lf-row ev">
            <div class="lf-text">
              <strong>{{ pick(ev, ['name', 'Name', 'title', 'Title'], 'Realm Event') }}</strong>
              <div class="lf-sub">{{ pick(ev, ['description', 'Description', 'schedule', 'Schedule', 'source', 'Source', 'day', 'Day', 'time', 'Time'], 'Scheduled') }}</div>
            </div>
            <span class="badge badge-cyan tabular">
              {{ pick(ev, ['isActive', 'IsActive']) ? 'LIVE' : pick(ev, ['startUtc', 'StartUtc', 'nextAt', 'NextAt', 'nextRun', 'NextRun']) ? formatCountdown(pick(ev, ['startUtc', 'StartUtc', 'nextAt', 'NextAt', 'nextRun', 'NextRun']), site.nowMs) : pick(ev, ['countdown', 'Countdown'], 'Soon') }}
            </span>
          </div>
          <div v-if="!events.length" class="mini-empty">No upcoming events returned.</div>
        </div>
      </section>
    </div>

    <ItemTooltip v-if="hovered && !pinned" :item="hovered" :position="tipPos" />
    <ItemTooltip v-if="pinned" :item="pinned" :pinned="true" @close="pinned = null" />
  </div>
</template>

<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref } from 'vue'
import { CalendarClock, Gem, MessageSquare, Pause, Play, Radio, RefreshCw, Shield, Skull, Swords } from 'lucide-vue-next'
import ItemTooltip from '@/components/ItemTooltip.vue'
import { api } from '@/api/client'
import { useSiteStore } from '@/stores/site'
import { extractArray, formatCountdown, getUniqueIcon, onImgFallback, pick, timeAgo } from '@/utils/format'

const site = useSiteStore()
const filterDefs = [
  { key: 'all', label: 'All Streams' },
  { key: 'sox', label: 'SOX Drops' },
  { key: 'unique', label: 'Uniques' },
  { key: 'pvp', label: 'PvP' },
  { key: 'job', label: 'Job' },
  { key: 'global', label: 'Globals' },
  { key: 'events', label: 'Events' }
]
const activeFilter = ref('all')
const autoRefresh = ref(true)
const countdown = ref(15)
const loading = ref(false)

const sox = ref<any[]>([])
const uniques = ref<any[]>([])
const pvp = ref<any[]>([])
const job = ref<any[]>([])
const globals = ref<any[]>([])
const events = ref<any[]>([])
const hovered = ref<any>(null)
const pinned = ref<any>(null)
const tipPos = ref({ x: 0, y: 0 })

let tickTimer: number | null = null

function show(key: string) {
  return activeFilter.value === 'all' || activeFilter.value === key
}

function toggleAuto() {
  autoRefresh.value = !autoRefresh.value
  countdown.value = 15
}

async function fetchAll() {
  loading.value = true
  countdown.value = 15
  const res = await Promise.allSettled([
    api.soxLog({ limit: 20 }),
    api.uniqueHistory({ limit: 20 }),
    api.pvpLog({ limit: 20 }),
    api.jobLog({ limit: 20 }),
    api.globalHistory({ limit: 20 }),
    api.eventSchedule()
  ])
  if (res[0].status === 'fulfilled') sox.value = extractArray(res[0].value)
  if (res[1].status === 'fulfilled') uniques.value = extractArray(res[1].value)
  if (res[2].status === 'fulfilled') pvp.value = extractArray(res[2].value)
  if (res[3].status === 'fulfilled') job.value = extractArray(res[3].value)
  if (res[4].status === 'fulfilled') globals.value = extractArray(res[4].value)
  if (res[5].status === 'fulfilled') events.value = extractArray(res[5].value)
  loading.value = false
}

onMounted(() => {
  fetchAll()
  tickTimer = window.setInterval(() => {
    if (!autoRefresh.value) return
    countdown.value--
    if (countdown.value <= 0) fetchAll()
  }, 1000)
})

onBeforeUnmount(() => {
  if (tickTimer !== null) clearInterval(tickTimer)
})
</script>

<style scoped>
.lf-toolbar {
  padding: 15px 18px;
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 14px;
  flex-wrap: wrap;
  margin-bottom: 22px;
}
.lf-chips { display: flex; flex-wrap: wrap; gap: 7px; }
.chip {
  padding: 6px 13px;
  border-radius: 999px;
  border: 1px solid rgba(255,255,255,0.12);
  background: rgba(6,9,16,0.72);
  color: var(--text-secondary);
  font-size: 11.5px;
  font-weight: 700;
  cursor: pointer;
}
.chip.active { background: linear-gradient(135deg, #f5d487, #d9a441); color: #0b0d14; border-color: #fff0c2; }
.lf-controls { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; }
.spin { animation: spin 0.9s linear infinite; }
@keyframes spin { to { transform: rotate(360deg); } }

.war-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(380px, 1fr));
  gap: 18px;
}
.sp-body { max-height: 360px; overflow-y: auto; display: flex; flex-direction: column; gap: 8px; }
.lf-row {
  display: flex;
  align-items: center;
  gap: 11px;
  padding: 9px 11px;
  border-radius: 8px;
  background: rgba(255,255,255,0.025);
  border-left: 3px solid transparent;
  font-size: 13px;
}
.lf-row.sox { border-left-color: #c77dff; cursor: pointer; }
.lf-row.sox:hover { background: rgba(199,125,255,0.08); }
.lf-row.unique { border-left-color: #ef4444; }
.lf-row.pvp { border-left-color: #4cc9f0; }
.lf-row.job { border-left-color: #f5d487; }
.lf-row.global { border-left-color: #fcd34d; }
.lf-row.ev { border-left-color: #10b981; }
.lf-text { flex: 1; min-width: 0; }
.lf-sub { font-size: 11.5px; color: var(--text-muted); }
.lf-time { font-size: 11px; color: var(--text-muted); white-space: nowrap; }

.sox-frame { position: relative; width: 36px; height: 36px; border-radius: 6px; background: #060910; overflow: hidden; flex-shrink: 0; display: flex; align-items: center; justify-content: center; }
.sox-frame img { width: 32px; height: 32px; object-fit: contain; }
.sox-frame .seal-ov { position: absolute; inset: 0; width: 100%; height: 100%; mix-blend-mode: screen; }
.u-ico { width: 34px; height: 34px; border-radius: 6px; object-fit: cover; flex-shrink: 0; }
.mini-empty { text-align: center; padding: 26px 10px; color: var(--text-muted); font-size: 13px; }
@media (max-width: 560px) { .war-grid { grid-template-columns: 1fr; } }
</style>
