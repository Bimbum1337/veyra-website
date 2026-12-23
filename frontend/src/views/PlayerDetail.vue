<template>
  <div class="page-section container">
    <div v-if="loading" class="loading-box panel-ornate">
      <div class="summon-ring"></div>
      <div class="font-display text-gold" style="margin-top: 14px">Summoning Warrior Archives...</div>
    </div>

    <div v-else-if="!player" class="panel-ornate empty-state" style="padding: 70px 24px">
      <ShieldAlert :size="44" class="text-gold" />
      <h2 class="font-display text-gradient-gold" style="margin: 14px 0 8px">Player Not Found</h2>
      <p>The archives hold no record of <strong>{{ route.params.name }}</strong>.</p>
      <router-link to="/ranking" class="btn btn-gold" style="margin-top: 16px">Back to Hall of Fame</router-link>
    </div>

    <template v-else>
      <!-- Back Breadcrumb -->
      <div style="margin-bottom: 16px; display: flex; justify-content: space-between; gap: 10px; flex-wrap: wrap">
        <router-link to="/ranking" class="btn btn-obsidian btn-sm">
          <ArrowLeft :size="14" /> Back to Rankings
        </router-link>
        <router-link :to="'/compare?left=' + encodeURIComponent(charName)" class="btn btn-arcane btn-sm">
          <Swords :size="14" /> Compare Warrior
        </router-link>
      </div>

      <!-- 3-Column Hero Detail Grid -->
      <div class="player-grid">
        <!-- Col 1: Full Hero Card -->
        <aside class="panel-ornate hero-card">
          <div class="hc-portrait-wrap">
            <div class="hc-glow"></div>
            <div class="hc-crest-hero">
              <img
                v-if="guildCrest"
                :src="getGuildCrestUrl(guildCrest)"
                class="hc-crest-lg"
                alt="Guild Crest"
              />
              <img :src="getRaceIcon(race)" class="hc-race-lg" alt="Race" />
            </div>
            <div class="hc-class-chip">
              {{ race === 'europe' ? 'European' : 'Chinese' }} • Lv. {{ level }}
            </div>
          </div>

          <div class="hc-identity">
            <div class="hc-name-row">
              <span class="pulse-dot" :class="isOnline ? 'online' : 'offline'"></span>
              <h1 class="font-display text-gradient-gold">{{ charName }}</h1>
              <img v-if="vipIcon" :src="vipIcon" class="hc-vip" :title="'VIP ' + vipLevel" alt="VIP" />
            </div>

            <div v-if="hwanTitle" class="hc-title">{{ hwanTitle }}</div>

            <div class="hc-badges">
              <span class="badge badge-gold">LVL {{ level }}</span>
              <span v-if="jobIcon" class="badge badge-cyan">
                <img :src="jobIcon" style="width: 14px; height: 14px" alt="Job" />
                {{ jobLabel }} {{ jobLevel > 0 ? 'Lv.' + jobLevel : '' }}
              </span>
              <span class="badge" :class="isOnline ? 'badge-online' : 'badge-offline'">
                {{ isOnline ? 'Online' : 'Offline' }}
              </span>
            </div>

            <!-- Guild Link + Crest -->
            <router-link
              v-if="guildName && guildName !== 'None'"
              :to="'/ranking/guild/' + encodeURIComponent(guildName)"
              class="hc-guild"
            >
              <img
                v-if="guildCrest"
                :src="getGuildCrestUrl(guildCrest)"
                class="hc-crest"
                alt="Guild Crest"
              />
              <Shield v-else :size="15" class="text-gold" />
              <span>{{ guildName }}</span>
            </router-link>

            <!-- Item Points Power Gauge -->
            <div class="power-gauge">
              <div class="pg-top">
                <span>ITEM POINTS</span>
                <strong class="tabular text-gold">{{ formatNumber(itemPoints) }}</strong>
              </div>
              <div class="pg-track">
                <div class="pg-fill" :style="{ width: Math.min(100, (itemPoints / 2500) * 100) + '%' }"></div>
              </div>
            </div>
          </div>
        </aside>

        <!-- Col 2: Interactive 3D Silkroad Paperdoll -->
        <section class="panel-ornate paperdoll-panel">
          <div class="panel-header">
            <h3 class="panel-title"><Swords :size="15" /> Gear &amp; Loadout</h3>
            <span class="badge badge-gold">3D Interactive</span>
          </div>
          <div class="panel-body">
            <CharacterPaperdoll :items="equippedMap" :model-id="modelId" :char-name="charName" />
          </div>
        </section>

        <!-- Col 3: Vitality, STR/INT, Masteries, Skills -->
        <aside class="panel-ornate stats-panel">
          <div class="panel-header">
            <h3 class="panel-title"><Activity :size="15" /> Attributes &amp; Build</h3>
          </div>
          <div class="panel-body">
            <!-- HP / MP Bars -->
            <div class="vit-bar hp">
              <div class="vb-lbl"><span>HP</span><strong class="tabular">{{ formatNumber(hp) }}</strong></div>
              <div class="vb-fill"></div>
            </div>
            <div class="vit-bar mp">
              <div class="vb-lbl"><span>MP</span><strong class="tabular">{{ formatNumber(mp) }}</strong></div>
              <div class="vb-fill"></div>
            </div>

            <!-- STR / INT Split Bar -->
            <div class="split-box">
              <div class="split-nums">
                <div><span class="lbl">STR</span><strong class="tabular">{{ strVal }}</strong></div>
                <div style="text-align: right"><span class="lbl">INT</span><strong class="tabular">{{ intVal }}</strong></div>
              </div>
              <div class="split-track">
                <div class="split-str" :style="{ width: strPct + '%' }"></div>
                <div class="split-int" :style="{ width: (100 - strPct) + '%' }"></div>
              </div>
            </div>

            <!-- Mastery Tree -->
            <div v-if="masteries.length" class="sub-block">
              <h4>Mastery Tree</h4>
              <div class="mastery-grid">
                <div
                  v-for="(m, i) in masteries"
                  :key="i"
                  class="mastery-tile"
                  :title="`${pick(m, ['name', 'Name'], 'Mastery')} Lv.${pick(m, ['level', 'Level'], 0)}`"
                >
                  <img :src="pick(m, ['iconUrl', 'IconUrl', 'icon', 'Icon'], '/assets/images/slot.png')" alt="Mastery" @error="(e) => onImgFallback(e)" />
                  <span class="m-lvl">{{ pick(m, ['level', 'Level'], 0) }}</span>
                </div>
              </div>
            </div>

            <!-- Active Skills Grid -->
            <div v-if="activeSkills.length" class="sub-block">
              <h4>Active Skills</h4>
              <div class="skill-grid">
                <div
                  v-for="(sk, i) in activeSkills"
                  :key="i"
                  class="skill-tile"
                  @mouseenter="(e) => { hoveredSkill = sk; skillPos = { x: e.clientX, y: e.clientY } }"
                  @mousemove="(e) => { skillPos = { x: e.clientX, y: e.clientY } }"
                  @mouseleave="hoveredSkill = null"
                >
                  <img :src="pick(sk, ['icon', 'Icon'], '/assets/images/slot.png')" alt="Skill" @error="(e) => onImgFallback(e)" />
                </div>
              </div>
            </div>
          </div>
        </aside>
      </div>

      <!-- Tabbed Combat / Unique / Global Feeds -->
      <section class="panel-ornate" style="margin-top: 22px">
        <div class="panel-header">
          <h3 class="panel-title"><Flame :size="15" /> Combat Chronicles</h3>
          <div class="feed-tabs">
            <button v-for="t in feedTabs" :key="t.key" :class="{ active: feedTab === t.key }" @click="feedTab = t.key">
              {{ t.label }} ({{ feedRows(t.key).length }})
            </button>
          </div>
        </div>
        <div class="panel-body">
          <div v-if="currentFeed.length" class="history-list">
            <div v-for="(entry, i) in currentFeed" :key="i" class="hist-row">
              <div class="hist-main">{{ formatFeedEntry(entry) }}</div>
              <span class="hist-time">{{ timeAgo(pick(entry, ['atUtc', 'AtUtc', 'time', 'Time', 'killedAt', 'KilledAt', 'date', 'Date', 'createdAt', 'CreatedAt'])) }}</span>
            </div>
          </div>
          <div v-else class="empty-state" style="padding: 32px 16px">
            No {{ feedTab.toUpperCase() }} entries recorded for {{ charName }}.
          </div>
        </div>
      </section>
    </template>

    <!-- Skill Tooltip -->
    <Teleport to="body">
      <div
        v-if="hoveredSkill"
        class="skill-tip"
        :style="{ left: (skillPos.x + 14) + 'px', top: (skillPos.y + 14) + 'px' }"
      >
        <div class="st-head">
          <img :src="pick(hoveredSkill, ['icon', 'Icon'], '/assets/images/slot.png')" alt="Skill" />
          <div>
            <strong>{{ pick(hoveredSkill, ['name', 'Name'], 'Skill') }}</strong>
            <div style="font-size: 11px; color: var(--gold-200)">Level {{ pick(hoveredSkill, ['level', 'Level'], 1) }}</div>
          </div>
        </div>
        <p v-if="pick(hoveredSkill, ['description', 'Description'])" class="st-desc">
          {{ pick(hoveredSkill, ['description', 'Description']) }}
        </p>
      </div>
    </Teleport>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { Activity, ArrowLeft, Flame, Shield, ShieldAlert, Swords } from 'lucide-vue-next'
import CharacterPaperdoll from '@/components/CharacterPaperdoll.vue'
import { api } from '@/api/client'
import {
  extractArray,
  formatNumber,
  getGuildCrestUrl,
  getHwanTitle,
  getJobIcon,
  getJobLabel,
  getRaceIcon,
  getVipIcon,
  onImgFallback,
  pick,
  timeAgo
} from '@/utils/format'

const route = useRoute()
const loading = ref(true)
const player = ref<any>(null)
const feedTab = ref<'pvp' | 'job' | 'unique' | 'global'>('pvp')
const hoveredSkill = ref<any>(null)
const skillPos = ref({ x: 0, y: 0 })

const feedTabs: { key: 'pvp' | 'job' | 'unique' | 'global'; label: string }[] = [
  { key: 'pvp', label: 'PvP Kills' },
  { key: 'job', label: 'Job Kills' },
  { key: 'unique', label: 'Unique Kills' },
  { key: 'global', label: 'Globals' }
]

const charName = computed(() => pick(player.value, ['name', 'Name', 'charName', 'CharName'], String(route.params.name || '')))
const modelId = computed(() => pick(player.value, ['modelId', 'ModelId', 'refObjId', 'RefObjId'], 14717))
const race = computed(() => pick(player.value, ['race', 'Race', 'country', 'Country'], 'China'))
const level = computed(() => pick(player.value, ['level', 'Level', 'curLevel', 'CurLevel'], 1))
const isOnline = computed(() => Boolean(pick(player.value, ['isOnline', 'IsOnline', 'online', 'Online'], false)))
const vipLevel = computed(() => Number(pick(player.value, ['vipLevel', 'VipLevel'], 0)))
const vipIcon = computed(() => pick(player.value, ['vipIcon', 'VipIcon']) || getVipIcon(vipLevel.value))
const hwanTitle = computed(() => getHwanTitle(pick(player.value, ['title', 'Title', 'hwanLevel', 'HwanLevel'], 0), race.value))
const guildName = computed(() => pick(player.value, ['guild', 'Guild', 'guildName', 'GuildName'], ''))
const guildCrest = computed(() => pick(player.value, ['guildCrestBase64', 'GuildCrestBase64', 'guildCrest', 'GuildCrest', 'crest', 'Crest'], ''))
const jobType = computed(() => pick(player.value, ['jobType', 'JobType', 'job', 'Job'], 0))
const jobLevel = computed(() => Number(pick(player.value, ['jobLevel', 'JobLevel'], 0)))
const jobIcon = computed(() => pick(player.value, ['jobIcon', 'JobIcon']) || getJobIcon(jobType.value))
const jobLabel = computed(() => getJobLabel(jobType.value))
const itemPoints = computed(() => Number(pick(player.value, ['itemPoints', 'ItemPoints', 'itemScore', 'ItemScore'], 0)))
const hp = computed(() => Number(pick(player.value, ['hp', 'Hp', 'maxHp', 'MaxHp'], 0)))
const mp = computed(() => Number(pick(player.value, ['mp', 'Mp', 'maxMp', 'MaxMp'], 0)))
const strVal = computed(() => Number(pick(player.value, ['str', 'Str', 'strength', 'Strength'], 0)))
const intVal = computed(() => Number(pick(player.value, ['int', 'Int', 'intellect', 'Intellect'], 0)))
const strPct = computed(() => {
  const total = strVal.value + intVal.value
  return total > 0 ? Math.round((strVal.value / total) * 100) : 50
})

const masteries = computed<any[]>(() => pick(player.value, ['masteries', 'Masteries'], []) || [])
const activeSkills = computed<any[]>(() => pick(player.value, ['activeSkills', 'ActiveSkills', 'skills', 'Skills'], []) || [])

const equippedMap = computed<Record<number, any>>(() => {
  const map: Record<number, any> = {}
  const equipRaw = pick<any>(player.value, ['equipment', 'Equipment', 'items', 'Items', 'inventory', 'Inventory'], [])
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
  const avatarsRaw = pick<any[]>(player.value, ['avatars', 'Avatars'], [])
  if (Array.isArray(avatarsRaw)) {
    for (const it of avatarsRaw) {
      const slot = Number(pick(it, ['slot', 'Slot'], -1))
      if (slot >= 0 && slot <= 4) map[slot + 13] = it
    }
  }
  const jobRaw = pick<any[]>(player.value, ['jobEquipment', 'JobEquipment'], [])
  if (Array.isArray(jobRaw)) {
    for (const it of jobRaw) {
      const slot = Number(pick(it, ['slot', 'Slot'], -1))
      if (slot >= 0 && slot <= 11) map[slot + 20] = it
    }
  }
  return map
})

const pvpFeed = ref<any[]>([])
const jobFeed = ref<any[]>([])
const uniqueFeed = ref<any[]>([])
const globalFeed = ref<any[]>([])

function feedRows(key: 'pvp' | 'job' | 'unique' | 'global'): any[] {
  if (key === 'pvp') return pvpFeed.value
  if (key === 'job') return jobFeed.value
  if (key === 'unique') return uniqueFeed.value
  return globalFeed.value
}
const currentFeed = computed(() => feedRows(feedTab.value))

function formatFeedEntry(entry: any): string {
  if (typeof entry === 'string') return entry
  const msg = pick<string>(entry, ['message', 'Message', 'text', 'Text', 'comment', 'Comment'], '')
  if (msg) return msg
  const killer = pick(entry, ['killerName', 'KillerName', 'killer', 'Killer'], charName.value)
  const target = pick(entry, ['targetName', 'TargetName', 'killedName', 'KilledName', 'victim', 'Victim', 'uniqueName', 'UniqueName', 'target', 'Target'], 'Opponent')
  const verb = feedTab.value === 'unique' ? 'slayed' : 'defeated'
  return `${killer} ${verb} ${target}`
}

async function loadPlayer(name: string) {
  if (!name) return
  loading.value = true
  pvpFeed.value = []
  jobFeed.value = []
  uniqueFeed.value = []
  globalFeed.value = []
  try {
    const res = await api.playerDetail(name)
    player.value = res?.data ?? res?.Data ?? res
    const [pvpRes, jobRes, uniqRes, globRes] = await Promise.allSettled([
      api.pvpLog({ search: name, pageSize: 15 }),
      api.jobLog({ search: name, pageSize: 15 }),
      api.uniqueHistory({ search: name, pageSize: 15 }),
      api.globalHistory({ search: name, pageSize: 15 })
    ])
    if (pvpRes.status === 'fulfilled') pvpFeed.value = extractArray(pvpRes.value)
    if (jobRes.status === 'fulfilled') jobFeed.value = extractArray(jobRes.value)
    if (uniqRes.status === 'fulfilled') uniqueFeed.value = extractArray(uniqRes.value)
    if (globRes.status === 'fulfilled') globalFeed.value = extractArray(globRes.value)
  } catch {
    player.value = null
  } finally {
    loading.value = false
  }
}

watch(() => route.params.name, (n) => loadPlayer(String(n || '')), { immediate: true })
</script>

<style scoped>
.loading-box {
  padding: 90px 20px;
  text-align: center;
  display: flex;
  flex-direction: column;
  align-items: center;
}
.summon-ring {
  width: 56px;
  height: 56px;
  border-radius: 50%;
  border: 3px solid rgba(217, 164, 65, 0.2);
  border-top-color: var(--gold-200);
  animation: spin 0.9s linear infinite;
}
@keyframes spin { to { transform: rotate(360deg); } }

.player-grid {
  display: grid;
  grid-template-columns: 300px 1fr 310px;
  gap: 20px;
  align-items: start;
}

.hero-card { padding: 24px 18px; text-align: center; }
.hc-portrait-wrap {
  position: relative;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 10px;
  padding: 18px 14px 10px;
  margin-bottom: 10px;
}
.hc-glow {
  position: absolute;
  width: 150px;
  height: 150px;
  border-radius: 50%;
  background: radial-gradient(circle, rgba(217, 164, 65, 0.22), transparent 70%);
}
.hc-crest-hero {
  position: relative;
  z-index: 2;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 12px;
}
.hc-crest-lg {
  width: 48px;
  height: 48px;
  border-radius: 10px;
  border: 1px solid rgba(217, 164, 65, 0.5);
  background: rgba(6, 9, 15, 0.85);
  padding: 4px;
}
.hc-race-lg {
  width: 56px;
  height: 56px;
  object-fit: contain;
}
.hc-class-chip {
  position: relative;
  z-index: 2;
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--gold-200);
  padding: 4px 12px;
  border-radius: 999px;
  background: rgba(217, 164, 65, 0.12);
  border: 1px solid rgba(217, 164, 65, 0.35);
}
.hc-portrait { max-height: 100%; max-width: 100%; object-fit: contain; position: relative; z-index: 2; }
.hc-race {
  position: absolute;
  bottom: 4px;
  right: 12px;
  width: 30px;
  height: 30px;
  z-index: 3;
}
.hc-name-row { display: flex; align-items: center; justify-content: center; gap: 8px; flex-wrap: wrap; }
.hc-name-row h1 { margin: 0; font-size: 24px; }
.hc-vip { height: 20px; border-radius: 3px; }
.hc-title { font-size: 12.5px; color: var(--arcane-cyan); margin-top: 4px; letter-spacing: 0.08em; text-transform: uppercase; }
.hc-badges { display: flex; justify-content: center; flex-wrap: wrap; gap: 6px; margin-top: 12px; }

.hc-guild {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  margin-top: 14px;
  padding: 7px 14px;
  border-radius: 8px;
  background: rgba(217, 164, 65, 0.08);
  border: 1px solid rgba(217, 164, 65, 0.28);
  color: var(--gold-200);
  font-weight: 700;
  font-size: 13px;
}
.hc-crest { width: 20px; height: 20px; border-radius: 4px; object-fit: cover; }

.power-gauge { margin-top: 20px; text-align: left; }
.pg-top { display: flex; justify-content: space-between; font-size: 11px; letter-spacing: 0.1em; color: var(--text-muted); margin-bottom: 6px; }
.pg-track { height: 9px; border-radius: 99px; background: rgba(255,255,255,0.08); overflow: hidden; }
.pg-fill { height: 100%; background: linear-gradient(90deg, #b07f28, #f5d487, #4cc9f0); border-radius: 99px; }

.vit-bar {
  position: relative;
  height: 28px;
  border-radius: 6px;
  overflow: hidden;
  background: rgba(0, 0, 0, 0.55);
  border: 1px solid rgba(255,255,255,0.1);
  margin-bottom: 9px;
}
.vb-lbl {
  position: relative;
  z-index: 2;
  height: 100%;
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 0 10px;
  font-size: 12px;
  text-shadow: 0 1px 3px #000;
}
.vb-fill { position: absolute; inset: 0; z-index: 1; }
.vit-bar.hp .vb-fill { background: linear-gradient(90deg, #7f1d1d, #dc2626); }
.vit-bar.mp .vb-fill { background: linear-gradient(90deg, #1e3a8a, #2563eb); }

.split-box { margin: 16px 0; }
.split-nums { display: flex; justify-content: space-between; margin-bottom: 6px; }
.split-nums .lbl { display: block; font-size: 10px; color: var(--text-muted); letter-spacing: 0.1em; }
.split-nums strong { font-family: var(--font-display); font-size: 18px; }
.split-track { display: flex; height: 9px; border-radius: 99px; overflow: hidden; }
.split-str { background: linear-gradient(90deg, #dc2626, #f59e0b); }
.split-int { background: linear-gradient(90deg, #3b82f6, #4cc9f0); }

.sub-block { margin-top: 18px; }
.sub-block h4 {
  font-family: var(--font-display);
  font-size: 11.5px;
  letter-spacing: 0.12em;
  text-transform: uppercase;
  color: var(--gold-200);
  margin: 0 0 10px;
}
.mastery-grid, .skill-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(38px, 1fr));
  gap: 7px;
}
.mastery-tile, .skill-tile {
  position: relative;
  width: 38px;
  height: 38px;
  border-radius: 6px;
  overflow: hidden;
  border: 1px solid rgba(217, 164, 65, 0.35);
  background: #060910;
  cursor: help;
}
.mastery-tile img, .skill-tile img { width: 100%; height: 100%; object-fit: cover; }
.m-lvl {
  position: absolute;
  bottom: 0;
  right: 0;
  font-size: 9px;
  font-weight: 800;
  color: #fde68a;
  background: rgba(0,0,0,0.82);
  padding: 0 3px;
}

.feed-tabs { display: flex; flex-wrap: wrap; gap: 6px; }
.feed-tabs button {
  padding: 5px 11px;
  border-radius: 6px;
  border: 1px solid rgba(255,255,255,0.12);
  background: transparent;
  color: var(--text-secondary);
  font-size: 11.5px;
  font-weight: 600;
  cursor: pointer;
}
.feed-tabs button.active {
  background: rgba(217, 164, 65, 0.2);
  border-color: var(--gold-400);
  color: var(--gold-200);
}
.history-list { display: flex; flex-direction: column; gap: 8px; }
.hist-row {
  display: flex;
  justify-content: space-between;
  gap: 12px;
  padding: 10px 13px;
  border-radius: 8px;
  background: rgba(255,255,255,0.03);
  border: 1px solid rgba(255,255,255,0.06);
  font-size: 13px;
}
.hist-time { font-size: 11.5px; color: var(--text-muted); white-space: nowrap; }

.skill-tip {
  position: fixed;
  z-index: 3500;
  width: 240px;
  padding: 11px;
  border-radius: 8px;
  background: rgba(8, 12, 22, 0.97);
  border: 1px solid var(--border-gold);
  pointer-events: none;
  box-shadow: 0 18px 40px rgba(0,0,0,0.75);
}
.st-head { display: flex; align-items: center; gap: 10px; }
.st-head img { width: 32px; height: 32px; border-radius: 5px; }
.st-desc { margin: 8px 0 0; font-size: 12px; color: var(--text-secondary); }

@media (max-width: 1100px) {
  .player-grid { grid-template-columns: 1fr; }
}
</style>
