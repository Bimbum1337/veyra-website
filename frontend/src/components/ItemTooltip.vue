<template>
  <Teleport to="body">
    <!-- Floating Hover Tooltip OR Click-Pinned Inspect Modal -->
    <div v-if="pinned" class="modal-backdrop" style="z-index: 3200" @click.self="$emit('close')">
      <div class="sro-tooltip pinned" :class="soxClass">
        <div class="pin-bar">
          <span class="pin-label">INSPECTED ITEM</span>
          <button class="pin-close" @click="$emit('close')" aria-label="Close">×</button>
        </div>
        <div class="tooltip-inner">
          <!-- Header -->
          <div class="tt-header">
            <div class="tt-icon-box" :class="soxClass">
              <img :src="norm.icon" :alt="norm.name" @error="(e) => onImgFallback(e)" />
              <img
                v-if="isSox"
                src="/assets/images/seal.gif"
                class="tt-seal"
                alt="Seal"
              />
              <span v-if="norm.plus > 0" class="tt-plus-corner">+{{ norm.plus }}</span>
            </div>
            <div class="tt-title-col">
              <h4 class="tt-name">
                {{ norm.name }}
                <span v-if="norm.plus > 0" class="tt-plus">(+{{ norm.plus }})</span>
              </h4>
              <div class="tt-badges">
                <span v-if="soxInfo.label" class="tt-sox-pill">{{ norm.soxName || soxInfo.label }}</span>
                <span v-if="norm.degree" class="tt-meta-pill">{{ degreePillText }}</span>
                <span v-if="norm.advance > 0" class="tt-adv-pill">Adv +{{ norm.advance }}</span>
                <span v-if="norm.itemPoints" class="tt-pts-pill">⚡ {{ formatNumber(norm.itemPoints) }} pts</span>
              </div>
            </div>
          </div>

          <!-- Basic Info -->
          <div v-if="hasInfo" class="tt-section">
            <div v-if="norm.sortOfItem" class="tt-row">
              <span class="tt-lbl">Sort of item</span>
              <span class="tt-val">{{ norm.sortOfItem }}</span>
            </div>
            <div v-if="norm.mountingPart" class="tt-row">
              <span class="tt-lbl">Mounting part</span>
              <span class="tt-val">{{ norm.mountingPart }}</span>
            </div>
            <div v-if="norm.degree" class="tt-row">
              <span class="tt-lbl">Degree</span>
              <span class="tt-val">{{ degreeFullText }}</span>
            </div>
          </div>

          <!-- White Stats with 0–100% variance progress bars -->
          <div v-if="parsedWhiteStats.length" class="tt-section">
            <div class="tt-sec-title">Base Attributes</div>
            <div v-for="(st, i) in parsedWhiteStats" :key="'w' + i" class="tt-white-stat">
              <div class="tt-white-row">
                <span class="tt-white-text">{{ st.text }}</span>
                <span v-if="st.pct !== null" class="tt-pct" :class="pctTone(st.pct)">{{ st.pct }}%</span>
              </div>
              <div v-if="st.pct !== null" class="tt-var-track">
                <div class="tt-var-fill" :class="pctTone(st.pct)" :style="{ width: Math.min(100, Math.max(0, st.pct)) + '%' }"></div>
              </div>
            </div>
          </div>

          <!-- Blue MagParam Stats -->
          <div v-if="parsedBlueStats.length" class="tt-section">
            <div class="tt-sec-title blue">Magic Options</div>
            <div v-for="(bl, i) in parsedBlueStats" :key="'b' + i" class="tt-blue-row">
              <span class="tt-blue-text" :class="{ negative: bl.isNegative }">{{ bl.text }}</span>
              <span v-if="bl.pct !== null" class="tt-blue-pill">{{ bl.pct }}%</span>
            </div>
          </div>

          <!-- Requirements -->
          <div v-if="hasReqs" class="tt-section tt-reqs">
            <div v-if="norm.requiredLevel" class="tt-row">
              <span class="tt-lbl">Required Level</span>
              <span class="tt-val tabular">Lv. {{ norm.requiredLevel }}</span>
            </div>
            <div v-if="norm.masteryLevel" class="tt-row">
              <span class="tt-lbl">Mastery Level</span>
              <span class="tt-val">{{ norm.masteryLevel }}</span>
            </div>
            <div v-if="norm.race" class="tt-row">
              <span class="tt-lbl">Race</span>
              <span class="tt-val">{{ norm.race }}</span>
            </div>
            <div v-if="norm.gender" class="tt-row">
              <span class="tt-lbl">Gender</span>
              <span class="tt-val">{{ norm.gender }}</span>
            </div>
            <div v-if="norm.expiry" class="tt-row expiry">
              <span class="tt-lbl">Expires</span>
              <span class="tt-val">{{ norm.expiry }}</span>
            </div>
          </div>

          <!-- Price with SRO Gold Digit Colorizer -->
          <div v-if="norm.price" class="tt-price-bar">
            <span class="tt-lbl">Gold Price</span>
            <span class="tt-gold tabular" v-html="formatGoldHtml(norm.price)"></span>
          </div>

          <div v-if="norm.advance > 0" class="tt-adv-footer">
            ✦ Enhanced with Advanced Elixir (+{{ norm.advance }})
          </div>
        </div>
      </div>
    </div>

    <div
      v-else-if="item"
      ref="tipRef"
      class="sro-tooltip floating"
      :class="soxClass"
      :style="floatingStyle"
    >
      <div class="tooltip-inner">
        <div class="tt-header">
          <div class="tt-icon-box" :class="soxClass">
            <img :src="norm.icon" :alt="norm.name" @error="(e) => onImgFallback(e)" />
            <img v-if="isSox" src="/assets/images/seal.gif" class="tt-seal" alt="Seal" />
            <span v-if="norm.plus > 0" class="tt-plus-corner">+{{ norm.plus }}</span>
          </div>
          <div class="tt-title-col">
            <h4 class="tt-name">
              {{ norm.name }}
              <span v-if="norm.plus > 0" class="tt-plus">(+{{ norm.plus }})</span>
            </h4>
            <div class="tt-badges">
              <span v-if="soxInfo.label" class="tt-sox-pill">{{ norm.soxName || soxInfo.label }}</span>
              <span v-if="norm.degree" class="tt-meta-pill">{{ degreePillText }}</span>
              <span v-if="norm.advance > 0" class="tt-adv-pill">Adv +{{ norm.advance }}</span>
              <span v-if="norm.itemPoints" class="tt-pts-pill">⚡ {{ formatNumber(norm.itemPoints) }}</span>
            </div>
          </div>
        </div>

        <div v-if="hasInfo" class="tt-section">
          <div v-if="norm.sortOfItem" class="tt-row"><span class="tt-lbl">Sort of item</span><span class="tt-val">{{ norm.sortOfItem }}</span></div>
          <div v-if="norm.mountingPart" class="tt-row"><span class="tt-lbl">Mounting part</span><span class="tt-val">{{ norm.mountingPart }}</span></div>
          <div v-if="norm.degree" class="tt-row"><span class="tt-lbl">Degree</span><span class="tt-val">{{ degreeFullText }}</span></div>
        </div>

        <div v-if="parsedWhiteStats.length" class="tt-section">
          <div v-for="(st, i) in parsedWhiteStats" :key="'fw' + i" class="tt-white-stat">
            <div class="tt-white-row">
              <span class="tt-white-text">{{ st.text }}</span>
              <span v-if="st.pct !== null" class="tt-pct" :class="pctTone(st.pct)">{{ st.pct }}%</span>
            </div>
            <div v-if="st.pct !== null" class="tt-var-track">
              <div class="tt-var-fill" :class="pctTone(st.pct)" :style="{ width: Math.min(100, Math.max(0, st.pct)) + '%' }"></div>
            </div>
          </div>
        </div>

        <div v-if="parsedBlueStats.length" class="tt-section">
          <div v-for="(bl, i) in parsedBlueStats" :key="'fb' + i" class="tt-blue-row">
            <span class="tt-blue-text" :class="{ negative: bl.isNegative }">{{ bl.text }}</span>
            <span v-if="bl.pct !== null" class="tt-blue-pill">{{ bl.pct }}%</span>
          </div>
        </div>

        <div v-if="hasReqs" class="tt-section tt-reqs">
          <div v-if="norm.requiredLevel" class="tt-row"><span class="tt-lbl">Required Level</span><span class="tt-val tabular">Lv. {{ norm.requiredLevel }}</span></div>
          <div v-if="norm.masteryLevel" class="tt-row"><span class="tt-lbl">Mastery Level</span><span class="tt-val">{{ norm.masteryLevel }}</span></div>
          <div v-if="norm.race" class="tt-row"><span class="tt-lbl">Race</span><span class="tt-val">{{ norm.race }}</span></div>
          <div v-if="norm.gender" class="tt-row"><span class="tt-lbl">Gender</span><span class="tt-val">{{ norm.gender }}</span></div>
          <div v-if="norm.expiry" class="tt-row expiry"><span class="tt-lbl">Expires</span><span class="tt-val">{{ norm.expiry }}</span></div>
        </div>

        <div v-if="norm.price" class="tt-price-bar">
          <span class="tt-lbl">Price</span>
          <span class="tt-gold tabular" v-html="formatGoldHtml(norm.price)"></span>
        </div>

        <div v-if="norm.advance > 0" class="tt-adv-footer">
          ✦ Advanced Elixir (+{{ norm.advance }})
        </div>
        <div class="tt-hint">Click slot to pin & inspect</div>
      </div>
    </div>
  </Teleport>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue'
import {
  formatGoldHtml,
  formatNumber,
  getSoxBadgeInfo,
  normalizeItem,
  onImgFallback,
  pick
} from '@/utils/format'

const props = withDefaults(
  defineProps<{
    item: any
    position?: { x: number; y: number }
    pinned?: boolean
  }>(),
  {
    position: () => ({ x: 0, y: 0 }),
    pinned: false
  }
)

defineEmits<{ (e: 'close'): void }>()

const tipRef = ref<HTMLElement | null>(null)
const norm = computed(() => normalizeItem(props.item))
const soxInfo = computed(() => getSoxBadgeInfo(norm.value.soxType))
const soxClass = computed(() => soxInfo.value.cls)
const isSox = computed(() => soxClass.value !== 'sox-normal')

const hasInfo = computed(() => Boolean(norm.value.sortOfItem || norm.value.mountingPart || norm.value.degree))
const hasReqs = computed(() =>
  Boolean(
    norm.value.requiredLevel ||
      norm.value.masteryLevel ||
      norm.value.race ||
      norm.value.gender ||
      norm.value.expiry
  )
)

const degreePillText = computed(() => {
  const s = String(norm.value.degree ?? '').trim()
  if (!s) return ''
  return s.toLowerCase().includes('degree') ? s : `D${s}`
})
const degreeFullText = computed(() => {
  const s = String(norm.value.degree ?? '').trim()
  if (!s) return ''
  return s.toLowerCase().includes('degree') ? s : `${s} degree`
})

function extractStat(entry: any): { text: string; pct: number | null; isNegative: boolean } {
  if (typeof entry === 'string') {
    const m = entry.match(/\(\+?(\d+(?:\.\d+)?)%\)/)
    const pct = m ? Math.round(Number(m[1])) : null
    return { text: entry, pct, isNegative: false }
  }
  const label = pick<string>(entry, ['desc', 'Desc', 'label', 'Label', 'name', 'Name', 'stat', 'Stat', 'text', 'Text'], '')
  const val = pick<string | number>(entry, ['value', 'Value', 'val', 'Val'], '')
  const pctRaw = pick<number>(entry, ['pct', 'Pct', 'percent', 'Percent', 'percentage', 'Percentage', 'variance', 'Variance'], -1)
  const lblStr = String(label || '')
  const valStr = val !== '' && val !== undefined && val !== null ? String(val) : ''
  const normLbl = lblStr.toLowerCase().replace(/\.$/, '').trim()
  const text = valStr
    ? (normLbl && valStr.toLowerCase().startsWith(normLbl) ? valStr : `${lblStr}: ${valStr}`)
    : lblStr
  let pct: number | null = pctRaw >= 0 && pctRaw <= 100 ? Math.round(pctRaw) : null
  if (pct === null && text) {
    const m = text.match(/\(\+?(\d+(?:\.\d+)?)%\)/)
    if (m) pct = Math.round(Number(m[1]))
  }
  const isNegative = Boolean(pick(entry, ['isNegative', 'IsNegative'], false))
  return { text, pct, isNegative }
}

const parsedWhiteStats = computed(() => (norm.value.whiteStats || []).map(extractStat).filter((s) => s.text))
const parsedBlueStats = computed(() => (norm.value.blueStats || []).map(extractStat).filter((s) => s.text))

function pctTone(pct: number): string {
  if (pct >= 90) return 'pct-perfect'
  if (pct >= 70) return 'pct-high'
  if (pct >= 45) return 'pct-mid'
  return 'pct-low'
}

const floatingStyle = computed(() => {
  const vw = typeof window !== 'undefined' ? window.innerWidth : 1280
  const vh = typeof window !== 'undefined' ? window.innerHeight : 800
  const tipW = 310
  const tipH = 380
  let x = (props.position?.x ?? 0) + 18
  let y = (props.position?.y ?? 0) + 16
  if (x + tipW > vw - 16) x = Math.max(12, (props.position?.x ?? 0) - tipW - 18)
  if (y + tipH > vh - 16) y = Math.max(12, vh - tipH - 16)
  return { left: `${x}px`, top: `${y}px` }
})
</script>

<style scoped>
.sro-tooltip {
  width: 312px;
  max-width: calc(100vw - 24px);
  border-radius: 10px;
  background: linear-gradient(180deg, rgba(13, 17, 29, 0.97) 0%, rgba(6, 8, 14, 0.98) 100%);
  border: 1px solid rgba(255, 255, 255, 0.16);
  box-shadow: 0 24px 60px rgba(0, 0, 0, 0.85), 0 0 0 1px rgba(0, 0, 0, 0.6);
  overflow: hidden;
  font-size: 12.5px;
  color: #e8ecf5;
}
.sro-tooltip.floating {
  position: fixed;
  z-index: 3000;
  pointer-events: none;
}
.sro-tooltip.pinned {
  width: 390px;
  pointer-events: auto;
}

.sro-tooltip.sox-star {
  border-color: rgba(76, 201, 240, 0.62);
  box-shadow: 0 24px 60px rgba(0,0,0,0.85), 0 0 24px rgba(76, 201, 240, 0.25);
}
.sro-tooltip.sox-moon {
  border-color: rgba(199, 125, 255, 0.65);
  box-shadow: 0 24px 60px rgba(0,0,0,0.85), 0 0 26px rgba(199, 125, 255, 0.28);
}
.sro-tooltip.sox-nova {
  border-color: rgba(56, 189, 248, 0.72);
  box-shadow: 0 24px 60px rgba(0,0,0,0.85), 0 0 28px rgba(56, 189, 248, 0.3);
}
.sro-tooltip.sox-sun {
  border-color: rgba(255, 209, 102, 0.78);
  box-shadow: 0 24px 60px rgba(0,0,0,0.85), 0 0 32px rgba(217, 164, 65, 0.36);
}

.pin-bar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 7px 14px;
  background: rgba(217, 164, 65, 0.1);
  border-bottom: 1px solid rgba(217, 164, 65, 0.22);
}
.pin-label {
  font-family: var(--font-display);
  font-size: 10px;
  letter-spacing: 0.18em;
  color: var(--gold-200);
}
.pin-close {
  background: transparent;
  border: 0;
  color: #cbd5e1;
  font-size: 20px;
  line-height: 1;
  cursor: pointer;
}
.pin-close:hover { color: #fff; }

.tooltip-inner { padding: 14px; }

.tt-header {
  display: flex;
  gap: 12px;
  align-items: center;
  padding-bottom: 12px;
  border-bottom: 1px solid rgba(255, 255, 255, 0.08);
}
.tt-icon-box {
  position: relative;
  width: 48px;
  height: 48px;
  flex-shrink: 0;
  border-radius: 7px;
  background: #060910;
  border: 1px solid rgba(255,255,255,0.16);
  display: flex;
  align-items: center;
  justify-content: center;
  overflow: hidden;
}
.tt-icon-box img { width: 40px; height: 40px; object-fit: contain; }
.tt-icon-box .tt-seal {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  mix-blend-mode: screen;
  opacity: 0.9;
}
.tt-plus-corner {
  position: absolute;
  bottom: 1px;
  right: 2px;
  font-size: 9px;
  font-weight: 800;
  color: #fde68a;
  text-shadow: 0 1px 3px #000;
}

.tt-name {
  margin: 0 0 5px;
  font-size: 13.5px;
  font-weight: 700;
  line-height: 1.25;
  color: #fff;
}
.sox-star .tt-name { color: #7dd3fc; }
.sox-moon .tt-name { color: #d8b4fe; }
.sox-nova .tt-name { color: #67e8f9; }
.sox-sun .tt-name {
  background: linear-gradient(90deg, #fff6dc, #ffd166, #d9a441);
  -webkit-background-clip: text;
  background-clip: text;
  color: transparent;
}
.tt-plus { color: #fde68a; }

.tt-badges { display: flex; flex-wrap: wrap; gap: 5px; }
.tt-sox-pill, .tt-meta-pill, .tt-adv-pill, .tt-pts-pill {
  padding: 2px 7px;
  border-radius: 4px;
  font-size: 10px;
  font-weight: 700;
  letter-spacing: 0.04em;
}
.tt-sox-pill { background: rgba(217,164,65,0.2); color: #f5d487; border: 1px solid rgba(217,164,65,0.45); }
.sox-star .tt-sox-pill { background: rgba(76,201,240,0.16); color: #7dd3fc; border-color: rgba(76,201,240,0.45); }
.sox-moon .tt-sox-pill { background: rgba(199,125,255,0.16); color: #e2b8ff; border-color: rgba(199,125,255,0.45); }
.tt-meta-pill { background: rgba(255,255,255,0.08); color: #cbd5e1; }
.tt-adv-pill { background: rgba(239,68,68,0.18); color: #fca5a5; border: 1px solid rgba(239,68,68,0.4); }
.tt-pts-pill { background: rgba(16,185,129,0.15); color: #6ee7b7; border: 1px solid rgba(16,185,129,0.35); }

.tt-section {
  padding: 9px 0;
  border-bottom: 1px solid rgba(255, 255, 255, 0.06);
}
.tt-section:last-child { border-bottom: 0; }
.tt-sec-title {
  font-size: 10px;
  text-transform: uppercase;
  letter-spacing: 0.14em;
  color: #94a3b8;
  margin-bottom: 6px;
  font-weight: 700;
}
.tt-sec-title.blue { color: #7dd3fc; }

.tt-row {
  display: flex;
  justify-content: space-between;
  gap: 10px;
  margin-bottom: 3px;
  font-size: 12px;
}
.tt-lbl { color: #8c96ab; }
.tt-val { color: #f1f5f9; font-weight: 600; text-align: right; }
.tt-row.expiry .tt-val { color: #fbbf24; }

.tt-white-stat { margin-bottom: 5px; }
.tt-white-row { display: flex; justify-content: space-between; gap: 8px; align-items: center; }
.tt-white-text { color: #e5eaf4; font-size: 12px; }
.tt-pct { font-size: 10.5px; font-weight: 700; font-variant-numeric: tabular-nums; }
.tt-pct.pct-perfect { color: #ffd166; }
.tt-pct.pct-high { color: #6ee7b7; }
.tt-pct.pct-mid { color: #7dd3fc; }
.tt-pct.pct-low { color: #94a3b8; }

.tt-var-track {
  height: 4px;
  background: rgba(255,255,255,0.08);
  border-radius: 99px;
  margin-top: 2px;
  overflow: hidden;
}
.tt-var-fill { height: 100%; border-radius: 99px; }
.tt-var-fill.pct-perfect { background: linear-gradient(90deg, #f59e0b, #ffd166); }
.tt-var-fill.pct-high { background: linear-gradient(90deg, #059669, #34d399); }
.tt-var-fill.pct-mid { background: linear-gradient(90deg, #0284c7, #4cc9f0); }
.tt-var-fill.pct-low { background: #64748b; }

.tt-blue-row {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 8px;
  margin-bottom: 4px;
}
.tt-blue-text { color: #7dd3fc; font-weight: 600; font-size: 12px; }
.tt-blue-text.negative { color: #fca5a5; }
.tt-blue-pill {
  font-size: 10px;
  padding: 1px 6px;
  border-radius: 99px;
  background: rgba(76,201,240,0.16);
  color: #bae6fd;
  font-variant-numeric: tabular-nums;
}

.tt-price-bar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-top: 8px;
  padding: 8px 10px;
  border-radius: 6px;
  background: rgba(217,164,65,0.08);
  border: 1px solid rgba(217,164,65,0.22);
}
.tt-gold { font-size: 13.5px; font-weight: 700; }

.tt-adv-footer {
  margin-top: 8px;
  color: #fca5a5;
  font-size: 11.5px;
  font-style: italic;
}
.tt-hint {
  margin-top: 8px;
  text-align: center;
  font-size: 10px;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: #64748b;
}
</style>
