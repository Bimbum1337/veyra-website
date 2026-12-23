<template>
  <div>
    <div style="margin-bottom: 14px">
      <router-link to="/admin/game-features/players" class="btn btn-obsidian btn-sm">← Back to Players</router-link>
    </div>

    <div v-if="loading" class="panel-ornate" style="padding: 60px; text-align: center">
      <div class="font-display text-gold">Loading GM Inspector...</div>
    </div>

    <template v-else-if="player">
      <!-- Header -->
      <div class="panel-ornate gm-head">
        <div>
          <div class="page-eyebrow" style="margin-bottom: 6px">GM Player &amp; Inventory Inspector</div>
          <h1 class="font-display text-gradient-gold" style="margin: 0; font-size: 28px">{{ charName }}</h1>
          <div style="color: var(--text-secondary); font-size: 13.5px; margin-top: 4px">
            CharID: #{{ charId }} • Lv. {{ pick(profile, ['level', 'Level', 'curLevel', 'CurLevel'], 1) }} •
            Gold: <span v-html="formatGoldHtml(pick(profile, ['remainGold', 'RemainGold', 'gold', 'Gold'], 0))"></span>
          </div>
        </div>
        <button class="btn btn-gold btn-sm" @click="addModal = true">+ Add Item</button>
      </div>

      <!-- Tabs -->
      <div class="gm-tabs">
        <button v-for="t in invTabs" :key="t.key" :class="{ active: tab === t.key }" @click="selectTab(t.key)">
          {{ t.label }}
        </button>
      </div>

      <!-- Pet Selector when on Pet Tab -->
      <div v-if="tab === 'pet' && pets.length" class="gm-tabs" style="margin-top: -8px">
        <button
          v-for="p in pets"
          :key="pick(p, ['cosId', 'CosId'])"
          :class="{ active: selectedPetId === pick(p, ['cosId', 'CosId']) }"
          @click="loadPetInventory(pick(p, ['cosId', 'CosId']))"
        >
          {{ pick(p, ['displayName', 'DisplayName', 'charName', 'CharName'], 'Pet') }} ({{ pick(p, ['itemCount', 'ItemCount'], 0) }})
        </button>
      </div>

      <!-- Item Grid -->
      <div v-if="tab !== 'logs'" class="panel-ornate" style="padding: 18px">
        <div v-if="tabItems.length" class="gm-item-grid">
          <div
            v-for="(it, i) in tabItems"
            :key="i"
            class="gm-slot-card"
            @mouseenter="(e) => { hovered = it; tipPos = { x: e.clientX, y: e.clientY } }"
            @mousemove="(e) => { tipPos = { x: e.clientX, y: e.clientY } }"
            @mouseleave="hovered = null"
          >
            <div class="gm-slot-img">
              <img :src="pick(it, ['iconUrl', 'IconUrl', 'icon', 'Icon'], '/assets/images/slot.png')" alt="Item" @error="(e) => onImgFallback(e)" />
              <span v-if="Number(pick(it, ['optLevel', 'OptLevel', 'plus', 'Plus'], 0)) > 0" class="gm-plus">+{{ pick(it, ['optLevel', 'OptLevel', 'plus', 'Plus']) }}</span>
              <span class="gm-slot-idx">#{{ pick(it, ['slot', 'Slot'], i) }}</span>
            </div>
            <div class="gm-slot-meta">
              <div class="gm-slot-name">{{ pick(it, ['name', 'Name', 'codeName', 'CodeName'], 'Item') }}</div>
              <button v-if="tab !== 'pet'" class="btn btn-danger btn-sm" style="padding: 3px 8px; font-size: 10px" @click.stop="deleteItem(it)">
                Delete
              </button>
            </div>
          </div>
        </div>
        <div v-else class="empty-state" style="padding: 40px">No items in {{ tab }}.</div>
      </div>

      <!-- Logs Tab -->
      <div v-else class="panel-ornate">
        <div class="table-wrap">
          <table class="mmo-table">
            <thead><tr><th>Event</th><th>Details</th><th>Date</th></tr></thead>
            <tbody>
              <tr v-for="(l, i) in logs" :key="i">
                <td><span class="badge badge-gold">{{ logKindLabel(l) }}</span></td>
                <td>{{ logDetailText(l) }}</td>
                <td>{{ formatDateTime(pick(l, ['atUtc', 'AtUtc', 'createdAt', 'CreatedAt', 'date', 'Date'])) }}</td>
              </tr>
              <tr v-if="!logs.length"><td colspan="3" style="text-align: center; padding: 28px; color: var(--text-muted)">No logs found.</td></tr>
            </tbody>
          </table>
        </div>
      </div>
    </template>

    <div v-else class="panel-ornate empty-state" style="padding: 60px 24px">
      <h2 class="font-display text-gradient-gold" style="margin: 0 0 8px">Unable to Load Character</h2>
      <p style="margin: 0 0 18px; color: var(--text-secondary)">{{ loadError || `No inspection data returned for CharID #${charId}.` }}</p>
      <button class="btn btn-gold btn-sm" @click="load">Retry Inspection</button>
    </div>

    <!-- Add Item Modal -->
    <Teleport to="body">
      <div v-if="addModal" class="modal-backdrop" @click.self="addModal = false">
        <div class="modal-card" style="padding: 24px">
          <h3 class="font-display text-gold" style="margin: 0 0 14px">Add Item to {{ charName }}</h3>
          <div class="form-group">
            <label class="form-label">Search Item Database</label>
            <div style="display: flex; gap: 8px">
              <input v-model="itemQuery" class="input" placeholder="e.g. Sun Sword, Elixir, Scroll..." @keyup.enter="searchDb" />
              <button type="button" class="btn btn-obsidian btn-sm" @click="searchDb">Find</button>
            </div>
            <div v-if="itemResults.length" class="ac-list">
              <button v-for="(r, i) in itemResults.slice(0, 8)" :key="i" class="ac-item" @click="selectDbItem(r)">
                <strong>{{ pick(r, ['name', 'Name'], '') }} (#{{ pick(r, ['refItemId', 'RefItemId'], '') }})</strong>
                <span style="font-size: 11px; color: var(--text-muted)">{{ pick(r, ['codeName', 'CodeName', 'codeName128', 'CodeName128'], '') }}</span>
              </button>
            </div>
          </div>
          <form @submit.prevent="submitAdd">
            <div class="form-group"><label class="form-label">RefItemID</label><input v-model.number="addForm.refItemId" type="number" min="1" class="input" required /></div>
            <div class="form-group"><label class="form-label">Item CodeName (info)</label><input v-model="addForm.codeName" class="input" readonly /></div>
            <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 12px">
              <div class="form-group"><label class="form-label">Quantity</label><input v-model.number="addForm.quantity" type="number" min="1" class="input" /></div>
              <div class="form-group"><label class="form-label">OptLevel (+Plus)</label><input v-model.number="addForm.plus" type="number" min="0" max="20" class="input" /></div>
            </div>
            <div style="display: flex; justify-content: flex-end; gap: 10px">
              <button type="button" class="btn btn-obsidian" @click="addModal = false">Cancel</button>
              <button type="submit" class="btn btn-gold">Grant Item</button>
            </div>
          </form>
        </div>
      </div>
    </Teleport>

    <ItemTooltip v-if="hovered" :item="hovered" :position="tipPos" />
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute } from 'vue-router'
import ItemTooltip from '@/components/ItemTooltip.vue'
import { api } from '@/api/client'
import { useSiteStore } from '@/stores/site'
import { extractArray, formatDateTime, formatGoldHtml, onImgFallback, pick } from '@/utils/format'

const route = useRoute()
const site = useSiteStore()
const charId = computed(() => String(route.params.id || ''))
const loading = ref(true)
const loadError = ref('')
const player = ref<any>(null)
const logs = ref<any[]>([])
const tab = ref<'equipment' | 'bag' | 'avatar' | 'storage' | 'pet' | 'logs'>('equipment')

const invTabs: { key: typeof tab.value; label: string }[] = [
  { key: 'equipment', label: 'Equipment' },
  { key: 'bag', label: 'Inventory Bag' },
  { key: 'avatar', label: 'Avatar' },
  { key: 'storage', label: 'Storage' },
  { key: 'pet', label: 'Pet Inventory' },
  { key: 'logs', label: 'GM Logs' }
]

const profile = computed(() => player.value?.profile ?? player.value?.Profile ?? player.value)
const charName = computed(() => pick(profile.value, ['charName', 'CharName', 'name', 'Name'], `Char #${charId.value}`))
const pets = computed<any[]>(() => pick(player.value, ['pets', 'Pets'], []) || [])
const selectedPetId = ref<number | null>(null)
const petItems = ref<any[]>([])
const hovered = ref<any>(null)
const tipPos = ref({ x: 0, y: 0 })

const tabItems = computed<any[]>(() => {
  if (!player.value) return []
  if (tab.value === 'equipment') return pick(profile.value, ['equipment', 'Equipment', 'equipped', 'Equipped'], []) || []
  if (tab.value === 'bag') return pick(player.value, ['inventory', 'Inventory', 'bag', 'Bag'], []) || []
  if (tab.value === 'avatar') return pick(profile.value, ['avatars', 'Avatars', 'avatar', 'Avatar'], []) || []
  if (tab.value === 'storage') return pick(player.value, ['chest', 'Chest', 'storage', 'Storage'], []) || []
  if (tab.value === 'pet') return petItems.value
  return []
})

const addModal = ref(false)
const itemQuery = ref('')
const itemResults = ref<any[]>([])
const addForm = reactive({ refItemId: 0, codeName: '', quantity: 1, plus: 0 })

function selectDbItem(r: any) {
  addForm.refItemId = Number(pick(r, ['refItemId', 'RefItemId', 'id', 'Id'], 0))
  addForm.codeName = pick(r, ['codeName', 'CodeName', 'codeName128', 'CodeName128'], '')
  itemResults.value = []
}

async function selectTab(next: typeof tab.value) {
  tab.value = next
  if (next === 'pet' && pets.value.length && !selectedPetId.value) {
    await loadPetInventory(pick(pets.value[0], ['cosId', 'CosId']))
  }
}

async function loadPetInventory(cosId: number) {
  if (!cosId) return
  selectedPetId.value = cosId
  try {
    petItems.value = extractArray(await api.adminPetInventory(cosId))
  } catch {
    petItems.value = []
  }
}

function logKindLabel(l: any): string {
  const kind = Number(pick(l, ['killKind', 'KillKind'], 0))
  if (kind === 1) return 'PVP'
  if (kind === 2) return 'JOB'
  if (kind === 3) return 'UNIQUE'
  return pick(l, ['type', 'Type', 'event', 'Event'], 'LOG')
}

function logDetailText(l: any): string {
  const explicit = pick<string>(l, ['message', 'Message', 'details', 'Details', 'description', 'Description'], '')
  if (explicit) return explicit
  const killer = pick(l, ['killerName', 'KillerName'], 'Unknown')
  const target = pick(l, ['targetName', 'TargetName', 'killedName', 'KilledName'], 'Target')
  return `${killer} → ${target}`
}

async function load() {
  loading.value = true
  loadError.value = ''
  player.value = null
  selectedPetId.value = null
  petItems.value = []
  const [p, l] = await Promise.allSettled([api.adminPlayerDetail(charId.value), api.adminPlayerLogs(charId.value)])
  if (p.status === 'fulfilled') {
    player.value = p.value?.data ?? p.value?.Data ?? p.value
  } else {
    loadError.value = p.reason?.message || 'Failed to load player inspection data.'
  }
  if (l.status === 'fulfilled') logs.value = extractArray(l.value)
  loading.value = false
}

async function searchDb() {
  if (!itemQuery.value.trim()) return
  try { itemResults.value = extractArray(await api.adminSearchItems(itemQuery.value.trim())) } catch { itemResults.value = [] }
}

async function submitAdd() {
  try {
    await api.adminAddItem({
      charId: Number(charId.value),
      refItemId: Number(addForm.refItemId),
      quantity: Number(addForm.quantity) || 1,
      optLevel: Number(addForm.plus) || 0
    })
    addModal.value = false
    site.notify('Item granted!', 'success')
    load()
  } catch (err: any) {
    site.notify(err.message || 'Add item failed.', 'error')
  }
}

async function deleteItem(it: any) {
  const ok = await site.confirm({
    title: 'Delete Item',
    message: `Remove "${pick(it, ['name', 'Name', 'codeName', 'CodeName'])}" from ${charName.value}?`,
    danger: true,
    confirmText: 'Delete'
  })
  if (!ok) return
  try {
    await api.adminDeleteItem({
      charId: Number(charId.value),
      itemId64: Number(pick(it, ['itemId64', 'ItemId64', 'id64', 'Id64', 'id', 'Id'], 0)),
      location: tab.value === 'avatar' ? 'avatar' : tab.value === 'storage' ? 'chest' : 'inventory'
    })
    site.notify('Item deleted.', 'info')
    load()
  } catch (err: any) {
    site.notify(err.message || 'Delete failed.', 'error')
  }
}

onMounted(load)
</script>

<style scoped>
.gm-head { padding: 22px 24px; display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 14px; margin-bottom: 18px; }
.gm-tabs { display: flex; flex-wrap: wrap; gap: 8px; margin-bottom: 18px; }
.gm-tabs button {
  padding: 8px 15px;
  border-radius: 8px;
  border: 1px solid rgba(255,255,255,0.12);
  background: rgba(11,15,26,0.8);
  color: var(--text-secondary);
  font-family: var(--font-display);
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  cursor: pointer;
}
.gm-tabs button.active { background: linear-gradient(135deg, #f5d487, #d9a441); color: #0b0d14; border-color: #fff0c2; }

.gm-item-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(220px, 1fr)); gap: 12px; }
.gm-slot-card {
  display: flex;
  gap: 11px;
  align-items: center;
  padding: 11px;
  border-radius: 8px;
  background: rgba(6,9,16,0.75);
  border: 1px solid rgba(255,255,255,0.08);
}
.gm-slot-img {
  position: relative;
  width: 44px;
  height: 44px;
  border-radius: 6px;
  background: #000;
  border: 1px solid rgba(217,164,65,0.35);
  overflow: hidden;
  flex-shrink: 0;
  display: flex;
  align-items: center;
  justify-content: center;
}
.gm-slot-img img { width: 38px; height: 38px; object-fit: contain; }
.gm-plus { position: absolute; bottom: 0; right: 2px; font-size: 9px; font-weight: 800; color: #fde68a; }
.gm-slot-idx { position: absolute; top: 0; left: 2px; font-size: 8.5px; color: #94a3b8; }
.gm-slot-meta { min-width: 0; flex: 1; display: flex; flex-direction: column; gap: 5px; align-items: flex-start; }
.gm-slot-name { font-size: 12.5px; font-weight: 700; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; max-width: 100%; }

.ac-list { margin-top: 6px; border: 1px solid var(--border-gold); border-radius: 6px; background: #0a0f1c; overflow: hidden; }
.ac-item { width: 100%; display: flex; flex-direction: column; align-items: flex-start; padding: 8px 11px; border: 0; background: transparent; cursor: pointer; border-bottom: 1px solid rgba(255,255,255,0.05); text-align: left; }
.ac-item:hover { background: rgba(217,164,65,0.14); }
</style>
