<template>
  <div class="page-section container">
    <div class="page-header">
      <div class="page-eyebrow"><Store :size="13" /> Live Consignment Market</div>
      <h1 class="page-title">Grand Bazaar</h1>
      <p class="page-subtitle">Browse live player listings directly from the Silkroad Open Market. Hover any item for variance bars &amp; blues, or click to pin inspection.</p>
    </div>

    <!-- Filters -->
    <div class="panel-ornate bz-toolbar">
      <div class="bz-chips">
        <button
          v-for="cat in categories"
          :key="cat.key"
          class="chip"
          :class="{ active: category === cat.key }"
          @click="category = cat.key; page = 1; fetchItems()"
        >
          {{ cat.label }}
        </button>
      </div>
      <div class="bz-controls">
        <input v-model="search" type="text" class="input" placeholder="Search item name..." @input="debouncedFetch" style="min-width: 210px" />
        <select v-model="sort" class="select" @change="page = 1; fetchItems()" style="width: 170px">
          <option value="newest">Newest Listed</option>
          <option value="price_asc">Price: Low → High</option>
          <option value="price_desc">Price: High → Low</option>
          <option value="ending">Ending Soon</option>
        </select>
      </div>
    </div>

    <!-- Grid -->
    <div v-if="loading" class="bz-grid">
      <div v-for="i in 8" :key="i" class="skeleton" style="height: 180px"></div>
    </div>

    <div v-else-if="items.length" class="bz-grid">
      <div
        v-for="(item, idx) in items"
        :key="idx"
        class="panel-ornate bz-card"
        :class="getSoxBadgeInfo(pick(item, ['soxType', 'SoxType', 'rarity', 'Rarity'])).cls"
        @mouseenter="(e) => showTip(item, e)"
        @mousemove="(e) => (tipPos = { x: e.clientX, y: e.clientY })"
        @mouseleave="hovered = null"
        @click="pinned = item"
      >
        <div class="bz-top">
          <div class="bz-icon">
            <img :src="pick(item, ['iconUrl', 'IconUrl', 'icon', 'Icon'], '/assets/images/slot.png')" alt="Item" @error="(e) => onImgFallback(e)" />
            <img v-if="isSox(item)" src="/assets/images/seal.gif" class="seal-ov" alt="Seal" />
            <span v-if="Number(pick(item, ['optLevel', 'OptLevel', 'plus', 'Plus'], 0)) > 0" class="bz-plus">+{{ pick(item, ['optLevel', 'OptLevel', 'plus', 'Plus']) }}</span>
          </div>
          <div style="min-width: 0; flex: 1">
            <div class="bz-name">{{ pick(item, ['name', 'Name', 'itemName', 'ItemName'], 'Unknown Item') }}</div>
            <div class="bz-seller">
              Seller:
              <router-link
                :to="'/ranking/player/' + encodeURIComponent(pick(item, ['sellerName', 'SellerName', 'seller', 'Seller', 'charName', 'CharName'], ''))"
                class="text-gold"
                @click.stop
              >
                {{ pick(item, ['sellerName', 'SellerName', 'seller', 'Seller', 'charName', 'CharName'], 'Merchant') }}
              </router-link>
            </div>
          </div>
        </div>

        <div class="bz-meta">
          <span v-if="pick(item, ['degree', 'Degree'])" class="badge badge-gold">{{ formatDegreeBadge(pick(item, ['degree', 'Degree'])) }}</span>
          <span v-if="getSoxBadgeInfo(pick(item, ['soxType', 'SoxType'])).label" class="badge badge-violet">
            {{ getSoxBadgeInfo(pick(item, ['soxType', 'SoxType'])).label }}
          </span>
          <span v-if="Number(pick(item, ['amount', 'Amount', 'quantity', 'Quantity'], 1)) > 1" class="badge badge-cyan">
            x{{ pick(item, ['amount', 'Amount', 'quantity', 'Quantity']) }}
          </span>
        </div>

        <div class="bz-price-row">
          <div class="bz-price tabular" v-html="formatGoldHtml(pick(item, ['price', 'Price', 'goldPrice', 'GoldPrice'], 0))"></div>
          <div class="bz-expiry tabular">
            <Clock :size="12" />
            {{ formatCountdown(pick(item, ['expiry', 'Expiry', 'endDate', 'EndDate', 'expireDate', 'ExpireDate']), site.nowMs) }}
          </div>
        </div>
      </div>
    </div>

    <div v-else class="panel-ornate empty-state" style="padding: 70px 20px; margin-top: 22px">
      <Store :size="40" style="opacity: 0.4" />
      <h3>No Listings Found</h3>
      <p>The Grand Bazaar has no matching items right now. Check back soon or try another category.</p>
    </div>

    <div v-if="totalPages > 1" class="pagination">
      <button class="page-btn" :disabled="page <= 1" @click="page--; fetchItems()">Prev</button>
      <button class="page-btn active">{{ page }} / {{ totalPages }}</button>
      <button class="page-btn" :disabled="page >= totalPages" @click="page++; fetchItems()">Next</button>
    </div>

    <ItemTooltip v-if="hovered && !pinned" :item="hovered" :position="tipPos" />
    <ItemTooltip v-if="pinned" :item="pinned" :pinned="true" @close="pinned = null" />
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { Clock, Store } from 'lucide-vue-next'
import ItemTooltip from '@/components/ItemTooltip.vue'
import { api } from '@/api/client'
import { useSiteStore } from '@/stores/site'
import { extractArray, extractTotal, formatCountdown, formatGoldHtml, getSoxBadgeInfo, onImgFallback, pick } from '@/utils/format'

const site = useSiteStore()
const categories = [
  { key: 'all', label: 'All' },
  { key: 'weapon', label: 'Weapons' },
  { key: 'armor', label: 'Armor' },
  { key: 'accessory', label: 'Accessories' },
  { key: 'alchemy', label: 'Alchemy' },
  { key: 'avatar', label: 'Avatars' },
  { key: 'pet', label: 'Pets' },
  { key: 'other', label: 'Other' }
]
const category = ref('all')
const search = ref('')
const sort = ref('newest')
const page = ref(1)
const pageSize = 24
const total = ref(0)
const items = ref<any[]>([])
const loading = ref(false)
const hovered = ref<any>(null)
const pinned = ref<any>(null)
const tipPos = ref({ x: 0, y: 0 })
let timer: number | null = null

const totalPages = computed(() => Math.max(1, Math.ceil(total.value / pageSize)))

function formatDegreeBadge(deg: any): string {
  const s = String(deg ?? '').trim()
  if (!s) return ''
  return s.toLowerCase().includes('degree') ? s : `D${s}`
}
function isSox(item: any) {
  return getSoxBadgeInfo(pick(item, ['soxType', 'SoxType', 'rarity', 'Rarity'])).cls !== 'sox-normal'
}
function showTip(item: any, e: MouseEvent) {
  hovered.value = item
  tipPos.value = { x: e.clientX, y: e.clientY }
}
function debouncedFetch() {
  if (timer) clearTimeout(timer)
  timer = window.setTimeout(() => { page.value = 1; fetchItems() }, 300)
}

async function fetchItems() {
  loading.value = true
  try {
    const res = await api.bazaarList({
      itemType: category.value === 'all' ? undefined : category.value,
      category: category.value === 'all' ? undefined : category.value,
      search: search.value.trim() || undefined,
      sort: sort.value,
      page: page.value,
      pageSize
    })
    items.value = extractArray(res)
    total.value = extractTotal(res, items.value.length)
  } catch {
    items.value = []
    total.value = 0
  } finally {
    loading.value = false
  }
}

onMounted(fetchItems)
</script>

<style scoped>
.bz-toolbar {
  padding: 16px;
  display: flex;
  flex-direction: column;
  gap: 14px;
  margin-bottom: 22px;
}
.bz-chips { display: flex; flex-wrap: wrap; gap: 7px; }
.chip {
  padding: 6px 14px;
  border-radius: 999px;
  border: 1px solid rgba(255,255,255,0.12);
  background: rgba(6, 9, 16, 0.7);
  color: var(--text-secondary);
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
}
.chip.active {
  background: linear-gradient(135deg, #f5d487, #d9a441);
  color: #0b0d14;
  border-color: #fff0c2;
}
.bz-controls { display: flex; gap: 10px; flex-wrap: wrap; }
.bz-controls .input { flex: 1; }

.bz-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(290px, 1fr));
  gap: 16px;
}
.bz-card {
  padding: 16px;
  cursor: pointer;
  display: flex;
  flex-direction: column;
  gap: 12px;
  transition: transform 0.2s ease, border-color 0.2s ease;
}
.bz-card:hover { transform: translateY(-4px); border-color: var(--gold-200); }
.bz-card.sox-star { border-color: rgba(76, 201, 240, 0.45); }
.bz-card.sox-moon { border-color: rgba(199, 125, 255, 0.5); }
.bz-card.sox-sun { border-color: rgba(255, 209, 102, 0.55); }

.bz-top { display: flex; gap: 12px; align-items: center; }
.bz-icon {
  position: relative;
  width: 48px;
  height: 48px;
  border-radius: 8px;
  background: #060910;
  border: 1px solid rgba(255,255,255,0.14);
  display: flex;
  align-items: center;
  justify-content: center;
  overflow: hidden;
  flex-shrink: 0;
}
.bz-icon img { width: 40px; height: 40px; object-fit: contain; }
.bz-icon .seal-ov { position: absolute; inset: 0; width: 100%; height: 100%; mix-blend-mode: screen; opacity: 0.85; }
.bz-plus {
  position: absolute;
  bottom: 1px;
  right: 2px;
  font-size: 9.5px;
  font-weight: 800;
  color: #fde68a;
  background: rgba(0,0,0,0.8);
  padding: 0 3px;
  border-radius: 3px;
}
.bz-name { font-weight: 700; font-size: 14px; color: #fff6dc; }
.bz-seller { font-size: 12px; color: var(--text-muted); margin-top: 2px; }
.bz-meta { display: flex; flex-wrap: wrap; gap: 6px; }
.bz-price-row {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding-top: 10px;
  border-top: 1px solid rgba(255,255,255,0.06);
}
.bz-price { font-size: 15px; font-weight: 800; }
.bz-expiry { display: inline-flex; align-items: center; gap: 4px; font-size: 11.5px; color: var(--text-muted); }
</style>
