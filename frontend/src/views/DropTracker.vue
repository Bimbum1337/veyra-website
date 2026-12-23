<template>
  <div class="page-section container">
    <div class="page-header">
      <div class="page-eyebrow"><Crosshair :size="13" /> {{ t('veyra.drops.eyebrow') }}</div>
      <h1 class="page-title">{{ t('veyra.drops.title') }}</h1>
      <p class="page-subtitle">{{ t('veyra.drops.subtitle') }}</p>
    </div>

    <div class="panel-ornate dt-bar">
      <div class="mode-switch">
        <button :class="{ active: mode === 'mob' }" @click="switchMode('mob')">
          <Skull :size="15" /> {{ t('veyra.drops.mobToItems', 'Monster → Items') }}
        </button>
        <button :class="{ active: mode === 'item' }" @click="switchMode('item')">
          <Package :size="15" /> {{ t('veyra.drops.itemToMob', 'Item → Monster') }}
        </button>
      </div>
      <form class="dt-form" @submit.prevent="runSearch">
        <input
          v-model="query"
          type="text"
          class="input"
          :placeholder="mode === 'item'
            ? t('veyra.drops.itemPlaceholder', 'Search item name (e.g. Silk, Intensifying Elixir, Proof)...')
            : t('veyra.drops.mobPlaceholder', 'Search monster name (e.g. Wing, Merikh, Roc, Sphinx)...')"
        />
        <button class="btn btn-gold" type="submit" :disabled="loading">
          <Search :size="15" /> {{ loading ? t('veyra.drops.searching', 'Searching...') : t('veyra.drops.search', 'Search') }}
        </button>
      </form>
      <div class="dt-chips">
        <button
          v-for="chip in activeChips"
          :key="chip.label"
          type="button"
          class="dt-chip"
          @click="applyChip(chip.value)"
        >
          {{ chip.label }}
        </button>
      </div>
    </div>

    <div v-if="selectedMobName" style="margin-bottom: 14px; display: flex; align-items: center; gap: 10px; flex-wrap: wrap">
      <button class="btn btn-obsidian btn-sm" @click="backToMobs">
        ← {{ selectedItem ? `Back to ${selectedItem.name}` : t('veyra.drops.backToMobs', 'Back to Monsters') }}
      </button>
      <span class="badge badge-gold">{{ t('veyra.drops.dropsFor', 'Drops for') }} {{ selectedMobName }}</span>
    </div>

    <div v-else-if="selectedItem" style="margin-bottom: 14px; display: flex; align-items: center; gap: 10px; flex-wrap: wrap">
      <button class="btn btn-obsidian btn-sm" @click="backToItems">← Back to Items</button>
      <span class="badge badge-gold">Monsters dropping {{ selectedItem.name }} ({{ selectedItem.rows.length }})</span>
    </div>

    <div v-if="loading" class="dt-grid">
      <div v-for="i in 6" :key="i" class="skeleton" style="height: 88px"></div>
    </div>

    <div v-else-if="isGroupedItemList && groupedItems.length" class="dt-grid">
      <div
        v-for="g in groupedItems"
        :key="g.key"
        class="panel-ornate dt-card clickable"
        @click="selectItem(g)"
      >
        <img
          :src="g.icon || '/assets/images/slot.png'"
          class="dt-icon"
          alt="Icon"
          @error="(e) => onImgFallback(e, '/assets/images/slot.png')"
        />
        <div class="dt-info">
          <div class="dt-name">{{ g.name }}</div>
          <div class="dt-sub">{{ g.codeName }}</div>
          <div class="dt-badges">
            <span class="badge badge-cyan tabular">Dropped by {{ g.rows.length }} monster{{ g.rows.length === 1 ? '' : 's' }}</span>
            <span v-if="g.chanceRange" class="badge badge-obsidian tabular">{{ g.chanceRange }}</span>
            <span class="badge badge-gold">View Monsters →</span>
          </div>
        </div>
      </div>
    </div>

    <div v-else-if="displayRows.length" class="dt-grid">
      <div
        v-for="(r, i) in displayRows"
        :key="i"
        class="panel-ornate dt-card"
        :class="{ clickable: isMobList || isItemMonstersView }"
        @click="onCardClick(r)"
      >
        <img
          :src="cardIcon(r)"
          class="dt-icon"
          alt="Icon"
          @error="(e) => onImgFallback(e, (isMobList || isItemMonstersView) ? '/assets/images/uniques/MOB_RM_ROC.png' : '/assets/images/slot.png')"
        />
        <div class="dt-info">
          <div class="dt-name">{{ cardTitle(r) }}</div>
          <div class="dt-sub">{{ cardSubtitle(r) }}</div>
          <div class="dt-badges">
            <span v-if="pick(r, ['monsterLevel', 'MonsterLevel', 'level', 'Level', 'mobLevel', 'MobLevel'])" class="badge badge-gold">Lv. {{ pick(r, ['monsterLevel', 'MonsterLevel', 'level', 'Level', 'mobLevel', 'MobLevel']) }}</span>
            <span v-if="chanceLabel(r)" class="badge badge-cyan tabular">{{ chanceLabel(r) }}</span>
            <span v-if="sourceLabel(r)" class="badge badge-obsidian">{{ sourceLabel(r) }}</span>
            <span v-if="qtyLabel(r)" class="badge badge-violet">{{ qtyLabel(r) }}</span>
            <span v-if="isMobList || isItemMonstersView" class="badge badge-gold">{{ t('veyra.drops.viewDrops', 'View Drops →') }}</span>
          </div>
        </div>
      </div>
    </div>

    <div v-else class="panel-ornate empty-state" style="padding: 64px 20px; margin-top: 20px">
      <Crosshair :size="40" style="opacity: 0.4" />
      <h3>{{ searched ? t('veyra.drops.emptyTitle', 'No Drops Found') : t('veyra.drops.promptTitle', 'Enter a Search Query') }}</h3>
      <p>{{ searched ? t('veyra.drops.emptyDesc', 'Try a broader keyword or switch lookup mode.') : t('veyra.drops.promptDesc', 'Discover exact monster drops, spawn levels, and drop rates across Veyra.') }}</p>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { Crosshair, Package, Search, Skull } from 'lucide-vue-next'
import { api } from '@/api/client'
import { extractArray, getUniqueIcon, onImgFallback, pick } from '@/utils/format'

interface GroupedItem {
  key: string
  name: string
  codeName: string
  icon: string
  chanceRange: string
  rows: any[]
}

const { t } = useI18n()

const mode = ref<'item' | 'mob'>('mob')
const query = ref('')
const results = ref<any[]>([])
const rawItemRows = ref<any[]>([])
const loading = ref(false)
const searched = ref(false)
const selectedMobName = ref('')
const selectedItem = ref<GroupedItem | null>(null)

const mobChips = [
  { label: 'All Bosses', value: '' },
  { label: 'Wing', value: 'Wing' },
  { label: 'Merikh', value: 'Merikh' },
  { label: 'Khulood', value: 'Khulood' },
  { label: 'Karkadann', value: 'Karkadann' },
  { label: 'Roc', value: 'Roc' },
  { label: 'Medusa', value: 'Medusa' },
  { label: 'Jupiter', value: 'Jupiter' },
  { label: 'Sphinx', value: 'Sphinx' },
  { label: 'Niya', value: 'Niya' }
]
const itemChips = [
  { label: 'Silk', value: 'Silk' },
  { label: 'Intensifying Elixir', value: 'Intensifying Elixir' },
  { label: 'Proof', value: 'Proof' },
  { label: 'Awaken', value: 'Awaken' },
  { label: 'Magic Pop', value: 'Magic Pop' },
  { label: 'Astral', value: 'Astral' },
  { label: 'Immortal', value: 'Immortal' },
  { label: 'Nova', value: 'Nova' }
]
const activeChips = computed(() => (mode.value === 'mob' ? mobChips : itemChips))

const isMobList = computed(() => mode.value === 'mob' && !selectedMobName.value)
const isGroupedItemList = computed(() => mode.value === 'item' && !selectedItem.value && !selectedMobName.value)
const isItemMonstersView = computed(() => mode.value === 'item' && Boolean(selectedItem.value) && !selectedMobName.value)

function formatPct(n: number): string {
  if (n >= 1) return `${Number(n.toFixed(2))}%`
  if (n > 0) return `${Number(n.toFixed(4))}%`
  return ''
}

const groupedItems = computed<GroupedItem[]>(() => {
  const map = new Map<string, { name: string; codeName: string; icon: string; rows: any[]; seen: Set<string>; minPct: number; maxPct: number }>()
  for (const r of rawItemRows.value) {
    const codeName = String(pick(r, ['itemCodeName', 'ItemCodeName', 'codeName', 'CodeName'], '') || '')
    const name = String(pick(r, ['itemName', 'ItemName', 'name', 'Name'], codeName || 'Item') || 'Item')
    const refId = String(pick(r, ['refItemId', 'RefItemId', 'itemRefObjId', 'ItemRefObjId'], '') || '')
    const key = (codeName || name || refId).toLowerCase()
    if (!key) continue
    let group = map.get(key)
    if (!group) {
      group = {
        name,
        codeName,
        icon: String(pick(r, ['itemIconUrl', 'ItemIconUrl', 'iconUrl', 'IconUrl', 'icon', 'Icon'], '') || ''),
        rows: [],
        seen: new Set<string>(),
        minPct: Number.POSITIVE_INFINITY,
        maxPct: Number.NEGATIVE_INFINITY
      }
      map.set(key, group)
    }
    const mobId = String(pick(r, ['monsterRefObjId', 'MonsterRefObjId', 'mobRefObjId', 'MobRefObjId', 'mobId', 'MobId'], '') || '')
    const mobName = String(pick(r, ['monsterName', 'MonsterName', 'mobName', 'MobName'], '') || '')
    const src = String(pick(r, ['dropSource', 'DropSource'], '') || '')
    const pctRaw = pick<number | null>(r, ['dropChancePercent', 'DropChancePercent'], null)
    const pct = pctRaw !== null && pctRaw !== undefined && !Number.isNaN(Number(pctRaw)) ? Number(pctRaw) : 0
    const dedup = `${mobId}|${mobName}|${src}|${pct}`
    if (group.seen.has(dedup)) continue
    group.seen.add(dedup)
    group.rows.push(r)
    if (pct > 0) {
      if (pct < group.minPct) group.minPct = pct
      if (pct > group.maxPct) group.maxPct = pct
    }
  }
  const out: GroupedItem[] = []
  for (const [key, g] of map.entries()) {
    g.rows.sort((a, b) => {
      const pa = Number(pick(a, ['dropChancePercent', 'DropChancePercent'], 0) || 0)
      const pb = Number(pick(b, ['dropChancePercent', 'DropChancePercent'], 0) || 0)
      if (pb !== pa) return pb - pa
      const la = Number(pick(a, ['monsterLevel', 'MonsterLevel', 'level', 'Level', 'mobLevel', 'MobLevel'], 0) || 0)
      const lb = Number(pick(b, ['monsterLevel', 'MonsterLevel', 'level', 'Level', 'mobLevel', 'MobLevel'], 0) || 0)
      return lb - la
    })
    let chanceRange = ''
    if (g.maxPct > 0) {
      chanceRange = g.minPct < g.maxPct ? `${formatPct(g.minPct)}–${formatPct(g.maxPct)}` : formatPct(g.maxPct)
    }
    out.push({ key, name: g.name, codeName: g.codeName, icon: g.icon, chanceRange, rows: g.rows })
  }
  return out
})

const displayRows = computed(() => {
  if (isItemMonstersView.value && selectedItem.value) return selectedItem.value.rows
  return results.value
})

function switchMode(next: 'item' | 'mob') {
  mode.value = next
  selectedMobName.value = ''
  selectedItem.value = null
  rawItemRows.value = []
  query.value = ''
  if (next === 'mob') runSearch()
  else {
    results.value = []
    searched.value = false
  }
}

function applyChip(val: string) {
  query.value = val
  runSearch()
}

function selectItem(group: GroupedItem) {
  selectedItem.value = group
  selectedMobName.value = ''
}

function backToItems() {
  selectedItem.value = null
  selectedMobName.value = ''
}

function backToMobs() {
  if (selectedItem.value) {
    selectedMobName.value = ''
    return
  }
  mode.value = 'mob'
  selectedMobName.value = ''
  runSearch()
}

function cardIcon(r: any): string {
  if (isMobList.value || isItemMonstersView.value) {
    return getUniqueIcon(pick(r, ['monsterCodeName', 'MonsterCodeName', 'codeName', 'CodeName', 'monsterName', 'MonsterName', 'name', 'Name']))
  }
  const itemIcon = pick<string>(r, ['itemIconUrl', 'ItemIconUrl', 'iconUrl', 'IconUrl', 'icon', 'Icon'], '')
  return itemIcon || '/assets/images/slot.png'
}

function cardTitle(r: any): string {
  if (isMobList.value || isItemMonstersView.value) {
    return pick(r, ['monsterName', 'MonsterName', 'mobName', 'MobName', 'name', 'Name'], 'Monster')
  }
  return pick(r, ['itemName', 'ItemName', 'name', 'Name'], 'Item')
}

function cardSubtitle(r: any): string {
  if (isMobList.value || isItemMonstersView.value) {
    return pick(r, ['monsterCodeName', 'MonsterCodeName', 'codeName', 'CodeName'], '')
  }
  return pick(r, ['itemCodeName', 'ItemCodeName', 'codeName', 'CodeName'], '')
}

function qtyLabel(r: any): string {
  if (isMobList.value) return ''
  const minQ = pick(r, ['minQuantity', 'MinQuantity', 'minQty', 'MinQty', 'quantity', 'Quantity', 'qty', 'Qty'])
  const maxQ = pick(r, ['maxQuantity', 'MaxQuantity'])
  if (minQ === undefined && maxQ === undefined) return ''
  if (maxQ !== undefined && Number(maxQ) > Number(minQ ?? 0)) return `Qty: ${minQ ?? 0}–${maxQ}`
  return `Qty: ${minQ ?? maxQ}`
}

function chanceLabel(r: any): string {
  if (isMobList.value) {
    const cnt = Number(pick(r, ['dropCount', 'DropCount'], 0))
    return cnt > 0 ? `${cnt} drops` : ''
  }
  const pct = pick<number | null>(r, ['dropChancePercent', 'DropChancePercent'], null)
  if (pct !== null && pct !== undefined && !Number.isNaN(Number(pct))) {
    const formatted = formatPct(Number(pct))
    if (formatted) return formatted
  }
  const rate = pick(r, ['dropRate', 'DropRate', 'rate', 'Rate', 'ratio', 'Ratio'])
  return rate ? String(rate) : ''
}

function sourceLabel(r: any): string {
  if (isMobList.value) return ''
  return String(pick(r, ['dropSource', 'DropSource'], '') || '')
}

function onCardClick(r: any) {
  if (isMobList.value || isItemMonstersView.value) {
    inspectMob(r, isItemMonstersView.value)
  }
}

async function runSearch() {
  loading.value = true
  searched.value = true
  selectedMobName.value = ''
  selectedItem.value = null
  try {
    if (mode.value === 'item') {
      const res = await api.dropSearch({ q: query.value.trim(), query: query.value.trim(), limit: 300 })
      rawItemRows.value = extractArray(res)
      results.value = []
    } else {
      const res = await api.dropMobs({ search: query.value.trim() || undefined, limit: 100 })
      rawItemRows.value = []
      results.value = extractArray(res)
    }
  } catch {
    rawItemRows.value = []
    results.value = []
  } finally {
    loading.value = false
  }
}

async function inspectMob(mob: any, fromDropRow: boolean) {
  const mobId = fromDropRow
    ? Number(pick(mob, ['monsterRefObjId', 'MonsterRefObjId', 'mobRefObjId', 'MobRefObjId', 'mobId', 'MobId'], 0))
    : Number(pick(mob, ['refObjId', 'RefObjId', 'monsterRefObjId', 'MonsterRefObjId', 'id', 'Id'], 0))
  if (!mobId) return
  loading.value = true
  selectedMobName.value = pick(mob, ['monsterName', 'MonsterName', 'mobName', 'MobName', 'name', 'Name'], `Mob #${mobId}`)
  try {
    const res = await api.dropSearch({ mobId, limit: 150 })
    results.value = extractArray(res)
  } catch {
    results.value = []
  } finally {
    loading.value = false
  }
}

onMounted(runSearch)
</script>

<style scoped>
.dt-bar { padding: 18px; display: flex; flex-direction: column; gap: 14px; margin-bottom: 22px; }
.mode-switch { display: flex; gap: 10px; flex-wrap: wrap; }
.mode-switch button {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  padding: 9px 18px;
  border-radius: 8px;
  border: 1px solid rgba(255,255,255,0.12);
  background: rgba(6, 9, 16, 0.72);
  color: var(--text-secondary);
  font-family: var(--font-display);
  font-size: 11.5px;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  cursor: pointer;
}
.mode-switch button.active {
  background: linear-gradient(135deg, #f5d487, #d9a441);
  color: #0b0d14;
  border-color: #fff0c2;
}
.dt-form { display: flex; gap: 10px; flex-wrap: wrap; }
.dt-form .input { flex: 1; min-width: 240px; }
.dt-chips { display: flex; flex-wrap: wrap; gap: 7px; }
.dt-chip {
  padding: 5px 11px;
  border-radius: 99px;
  border: 1px solid rgba(217, 164, 65, 0.28);
  background: rgba(255, 255, 255, 0.04);
  color: var(--text-secondary);
  font-size: 11.5px;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.15s ease;
}
.dt-chip:hover {
  border-color: var(--gold-200);
  color: var(--gold-200);
  background: rgba(217, 164, 65, 0.14);
}
.badge-obsidian {
  background: rgba(255, 255, 255, 0.06);
  color: var(--text-secondary);
  border: 1px solid rgba(255, 255, 255, 0.12);
}

.dt-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));
  gap: 14px;
}
.dt-card {
  display: flex;
  gap: 14px;
  align-items: center;
  padding: 15px;
  transition: transform 0.18s ease, border-color 0.18s ease;
}
.dt-card.clickable { cursor: pointer; }
.dt-card.clickable:hover { transform: translateY(-3px); border-color: var(--gold-200); }
.dt-icon {
  width: 48px;
  height: 48px;
  border-radius: 8px;
  border: 1px solid rgba(217, 164, 65, 0.35);
  background: #060910;
  object-fit: cover;
  flex-shrink: 0;
}
.dt-info { min-width: 0; flex: 1; }
.dt-name { font-weight: 700; font-size: 14.5px; color: #fff6dc; }
.dt-sub { font-size: 12px; color: var(--text-muted); margin-top: 2px; word-break: break-all; }
.dt-badges { display: flex; flex-wrap: wrap; gap: 6px; margin-top: 7px; }
</style>
