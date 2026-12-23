<template>
  <div class="paperdoll-wrap">
    <!-- Tab Selector -->
    <div class="pd-tabs">
      <button
        v-for="tab in tabs"
        :key="tab.id"
        class="pd-tab"
        :class="{ active: activeTab === tab.id }"
        @click="activeTab = tab.id"
      >
        {{ tab.label }}
        <span class="pd-tab-count">{{ countTabItems(tab.id) }}</span>
      </button>
    </div>

    <!-- Interactive 1:1 In-Game Inventory Paperdoll -->
    <div ref="stageRef" class="pd-stage">
      <div class="pd-aura"></div>
      <div class="pd-card">
        <div class="pd-bg" :style="{ backgroundImage: `url(${currentTab.bg})` }"></div>

        <!-- 1:1 Live 3D Character Viewport -->
        <div class="pd-char-center">
          <Character3DViewer :model-id="modelId" :items="items" :active-tab="activeTab" controls-bottom="92px" />
        </div>

        <!-- Equipment Slots Overlay -->
        <div class="pd-slots">
          <button
            v-for="slotDef in currentTab.slots"
            :key="slotDef.id"
            type="button"
            class="pd-slot"
            :class="[
              slotDef.cls,
              getItem(slotDef.id) ? 'filled' : 'empty',
              getSoxClass(getItem(slotDef.id))
            ]"
            :title="getItem(slotDef.id) ? undefined : slotDef.label"
            @mouseenter="(e) => onEnter(getItem(slotDef.id), e)"
            @mousemove="onMove"
            @mouseleave="onLeave"
            @click="onClick(getItem(slotDef.id))"
          >
            <template v-if="getItem(slotDef.id)">
              <img
                :src="getItem(slotDef.id).icon"
                :alt="getItem(slotDef.id).name"
                class="pd-item-img"
                @error="(e) => onImgFallback(e)"
              />
              <img
                v-if="isSox(getItem(slotDef.id))"
                src="/assets/images/seal.gif"
                class="pd-seal"
                alt="SOX"
              />
              <span v-if="getItem(slotDef.id).plus > 0" class="pd-plus">+{{ getItem(slotDef.id).plus }}</span>
              <span v-if="getItem(slotDef.id).advance > 0" class="pd-adv">A{{ getItem(slotDef.id).advance }}</span>
            </template>
            <span v-else class="pd-slot-hint">{{ slotDef.short }}</span>
          </button>
        </div>

        <div class="pd-glare"></div>
      </div>
    </div>

    <div class="pd-caption">
      Drag character to rotate 360° • Hover gear for live stats • Click to pin
    </div>

    <!-- Hover Tooltip -->
    <ItemTooltip v-if="hoveredItem && !pinnedItem" :item="hoveredItem" :position="mousePos" />

    <!-- Click-Pinned Inspect Modal -->
    <ItemTooltip v-if="pinnedItem" :item="pinnedItem" :pinned="true" @close="pinnedItem = null" />
  </div>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue'
import ItemTooltip from '@/components/ItemTooltip.vue'
import Character3DViewer from '@/components/Character3DViewer.vue'
import { getSoxBadgeInfo, normalizeItem, onImgFallback } from '@/utils/format'

const props = defineProps<{
  items: Record<number, any>
  modelId?: number | string
  charName?: string
}>()

interface SlotDef {
  id: number
  label: string
  short: string
  cls: string
}

const tabs: { id: 'equip' | 'avatar' | 'job'; label: string; bg: string; slots: SlotDef[] }[] = [
  {
    id: 'equip',
    label: 'Equipment',
    bg: '/assets/images/inventory_bg.png',
    slots: [
      { id: 6, label: 'Weapon', short: 'WPN', cls: 's-weapon' },
      { id: 7, label: 'Shield / Offhand', short: 'SHD', cls: 's-shield' },
      { id: 0, label: 'Helm', short: 'HLM', cls: 's-helm' },
      { id: 2, label: 'Shoulder', short: 'SHL', cls: 's-shoulder' },
      { id: 1, label: 'Chest', short: 'CHS', cls: 's-chest' },
      { id: 3, label: 'Gauntlets', short: 'GNT', cls: 's-gauntlets' },
      { id: 4, label: 'Legs / Pants', short: 'PNT', cls: 's-pants' },
      { id: 5, label: 'Boots', short: 'BTS', cls: 's-boots' },
      { id: 9, label: 'Earring', short: 'EAR', cls: 's-earring' },
      { id: 10, label: 'Necklace', short: 'NCK', cls: 's-necklace' },
      { id: 11, label: 'Ring Left', short: 'RG1', cls: 's-ring1' },
      { id: 12, label: 'Ring Right', short: 'RG2', cls: 's-ring2' },
      { id: 8, label: 'Suit / Extra', short: 'EXT', cls: 's-extra' }
    ]
  },
  {
    id: 'avatar',
    label: 'Avatar',
    bg: '/assets/images/inventory_bg_avatar.png',
    slots: [
      { id: 13, label: 'Avatar Hat', short: 'HAT', cls: 's-helm' },
      { id: 14, label: 'Avatar Dress', short: 'DRS', cls: 's-chest' },
      { id: 15, label: 'Avatar Attach', short: 'ATT', cls: 's-pants' },
      { id: 16, label: 'Avatar Flag', short: 'FLG', cls: 's-shoulder' },
      { id: 17, label: 'Devil Spirit', short: 'DVL', cls: 's-gauntlets' }
    ]
  },
  {
    id: 'job',
    label: 'Job',
    bg: '/assets/images/inventory_job_bg.png',
    slots: [
      { id: 20, label: 'Job Special 1', short: 'SP1', cls: 's-weapon' },
      { id: 21, label: 'Job Special 2', short: 'SP2', cls: 's-shield' },
      { id: 22, label: 'Job Helm', short: 'HLM', cls: 's-helm' },
      { id: 23, label: 'Job Shoulder', short: 'SHL', cls: 's-shoulder' },
      { id: 24, label: 'Job Chest', short: 'CHS', cls: 's-chest' },
      { id: 25, label: 'Job Gauntlets', short: 'GNT', cls: 's-gauntlets' },
      { id: 26, label: 'Job Pants', short: 'PNT', cls: 's-pants' },
      { id: 27, label: 'Job Boots', short: 'BTS', cls: 's-boots' },
      { id: 28, label: 'Job Earring', short: 'EAR', cls: 's-earring' },
      { id: 29, label: 'Job Necklace', short: 'NCK', cls: 's-necklace' },
      { id: 30, label: 'Job Ring 1', short: 'RG1', cls: 's-ring1' },
      { id: 31, label: 'Job Ring 2', short: 'RG2', cls: 's-ring2' }
    ]
  }
]

const activeTab = ref<'equip' | 'avatar' | 'job'>('equip')
const currentTab = computed(() => tabs.find((t) => t.id === activeTab.value)!)
const stageRef = ref<HTMLElement | null>(null)

function getItem(slotId: number) {
  const raw = props.items?.[slotId]
  return raw ? normalizeItem(raw) : null
}

function countTabItems(tabId: 'equip' | 'avatar' | 'job') {
  const t = tabs.find((x) => x.id === tabId)!
  return t.slots.filter((s) => Boolean(props.items?.[s.id])).length
}

function getSoxClass(item: any) {
  if (!item) return ''
  return getSoxBadgeInfo(item.soxType).cls
}

function isSox(item: any) {
  return item && getSoxBadgeInfo(item.soxType).cls !== 'sox-normal'
}

// Tooltip & pin state
const hoveredItem = ref<any>(null)
const pinnedItem = ref<any>(null)
const mousePos = ref({ x: 0, y: 0 })

function onEnter(item: any, e: MouseEvent) {
  if (!item) return
  hoveredItem.value = item.raw || item
  mousePos.value = { x: e.clientX, y: e.clientY }
}
function onMove(e: MouseEvent) {
  mousePos.value = { x: e.clientX, y: e.clientY }
}
function onLeave() {
  hoveredItem.value = null
}
function onClick(item: any) {
  if (!item) return
  pinnedItem.value = item.raw || item
  hoveredItem.value = null
}
</script>

<style scoped>
.paperdoll-wrap {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 16px;
}

.pd-tabs {
  display: flex;
  gap: 8px;
  padding: 5px;
  border-radius: 999px;
  background: rgba(6, 8, 14, 0.85);
  border: 1px solid rgba(217, 164, 65, 0.22);
}
.pd-tab {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 7px 16px;
  border-radius: 999px;
  border: 0;
  background: transparent;
  color: var(--text-secondary);
  font-family: var(--font-display);
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.1em;
  text-transform: uppercase;
  cursor: pointer;
  transition: all 0.22s ease;
}
.pd-tab:hover { color: var(--gold-200); }
.pd-tab.active {
  background: linear-gradient(135deg, #f5d487, #d9a441);
  color: #0b0d14;
  box-shadow: 0 4px 16px rgba(217, 164, 65, 0.35);
}
.pd-tab-count {
  font-family: var(--font-sans);
  font-size: 10px;
  padding: 1px 6px;
  border-radius: 99px;
  background: rgba(0, 0, 0, 0.28);
}

.pd-stage {
  position: relative;
  perspective: 950px;
  padding: 14px;
}
.pd-aura {
  position: absolute;
  inset: 10%;
  background: radial-gradient(circle, rgba(217, 164, 65, 0.22), rgba(76, 201, 240, 0.08) 45%, transparent 72%);
  filter: blur(26px);
  pointer-events: none;
}

/* Native SRO aspect 178 x 315 scaled up 1.48x -> 264 x 466 */
.pd-card {
  position: relative;
  width: 264px;
  height: 466px;
  border-radius: 12px;
  border: 1px solid rgba(217, 164, 65, 0.42);
  box-shadow: 0 30px 65px rgba(0, 0, 0, 0.78), 0 0 32px rgba(217, 164, 65, 0.15);
  overflow: hidden;
  transition: transform 0.18s ease-out;
  transform-style: preserve-3d;
  background: #080b14;
}
.pd-bg {
  position: absolute;
  inset: 0;
  background-size: 100% 100%;
  background-repeat: no-repeat;
  opacity: 0.96;
}
.pd-char-center {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  display: flex;
  align-items: center;
  justify-content: center;
  pointer-events: auto;
  z-index: 3;
}
.pd-slots {
  position: absolute;
  inset: 0;
  z-index: 5;
  pointer-events: none;
}
.pd-slot {
  position: absolute;
  width: 47px;
  height: 47px;
  padding: 0;
  pointer-events: auto;
  border-radius: 6px;
  border: 1px solid rgba(255, 255, 255, 0.14);
  background: rgba(5, 8, 15, 0.62);
  cursor: pointer;
  overflow: hidden;
  display: flex;
  align-items: center;
  justify-content: center;
  transition: transform 0.18s ease, border-color 0.18s ease, box-shadow 0.2s ease;
}
.pd-slot.empty {
  background: rgba(5, 8, 15, 0.28);
  border-color: rgba(255, 255, 255, 0.08);
}
.pd-slot-hint {
  font-size: 8.5px;
  letter-spacing: 0.06em;
  color: rgba(255, 255, 255, 0.22);
  font-weight: 700;
}
.pd-slot.filled:hover,
.pd-slot.empty:hover {
  transform: scale(1.12);
  z-index: 20;
  border-color: var(--gold-200);
  box-shadow: 0 0 16px rgba(217, 164, 65, 0.55);
}
.pd-slot.sox-star { border-color: rgba(76, 201, 240, 0.8); box-shadow: 0 0 12px rgba(76, 201, 240, 0.35); }
.pd-slot.sox-moon { border-color: rgba(199, 125, 255, 0.85); box-shadow: 0 0 14px rgba(199, 125, 255, 0.4); }
.pd-slot.sox-nova { border-color: rgba(56, 189, 248, 0.9); box-shadow: 0 0 14px rgba(56, 189, 248, 0.45); }
.pd-slot.sox-sun { border-color: rgba(255, 209, 102, 0.95); box-shadow: 0 0 18px rgba(255, 209, 102, 0.55); }

.pd-item-img {
  width: 100%;
  height: 100%;
  object-fit: cover;
}
.pd-seal {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  mix-blend-mode: screen;
  opacity: 0.85;
  pointer-events: none;
}
.pd-plus {
  position: absolute;
  bottom: 1px;
  right: 2px;
  font-size: 9.5px;
  font-weight: 800;
  color: #fde68a;
  background: rgba(0, 0, 0, 0.72);
  padding: 0 3px;
  border-radius: 3px;
  line-height: 1.25;
}
.pd-adv {
  position: absolute;
  top: 1px;
  left: 2px;
  font-size: 8.5px;
  font-weight: 800;
  color: #fca5a5;
  background: rgba(127, 29, 29, 0.82);
  padding: 0 3px;
  border-radius: 3px;
  line-height: 1.25;
}

.pd-glare {
  position: absolute;
  inset: 0;
  pointer-events: none;
  z-index: 6;
}

/* Exact percentage coordinates mapped from 178 x 315 native SRO paperdoll */
.s-weapon    { top: 4.1%;  left: 6.7%; }
.s-shield    { top: 4.1%;  left: 75.3%; }
.s-helm      { top: 27.3%; left: 2.8%; }
.s-shoulder  { top: 27.3%; left: 79.2%; }
.s-chest     { top: 40.3%; left: 2.8%; }
.s-gauntlets { top: 40.3%; left: 79.2%; }
.s-pants     { top: 54.0%; left: 2.8%; }
.s-boots     { top: 54.0%; left: 79.2%; }
.s-earring   { top: 67.9%; left: 2.8%; }
.s-necklace  { top: 67.9%; left: 79.2%; }
.s-ring1     { top: 81.6%; left: 2.8%; }
.s-ring2     { top: 81.6%; left: 79.2%; }
.s-extra     { top: 81.6%; left: 41.0%; }

.pd-caption {
  font-size: 11.5px;
  color: var(--text-muted);
  letter-spacing: 0.04em;
}
</style>
