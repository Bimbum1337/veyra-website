<template>
  <div class="page-section container">
    <div class="page-header">
      <div class="page-eyebrow"><Compass :size="13" /> Cap 130 Architect</div>
      <h1 class="page-title">Build &amp; Mastery Planner</h1>
      <p class="page-subtitle">Design your exact Chinese (260 mastery) or European (260 mastery) Lv.130 build with real STR/INT stat point math and HP/MP projections. Cold, Lightning &amp; Fire share one linked elemental cap for Chinese characters.</p>
    </div>

    <!-- Race Toggle -->
    <div class="race-switch">
      <button :class="{ active: race === 'china' }" @click="switchRace('china')">
        <img src="/assets/images/com_kindred_china.png" alt="China" />
        <div><strong>Chinese</strong><small>260 Mastery Cap</small></div>
      </button>
      <button :class="{ active: race === 'europe' }" @click="switchRace('europe')">
        <img src="/assets/images/com_kindred_europe.png" alt="Europe" />
        <div><strong>European</strong><small>260 Mastery Cap</small></div>
      </button>
    </div>

    <div class="planner-grid">
      <!-- Masteries Selector -->
      <section class="panel-ornate">
        <div class="panel-header">
          <h3 class="panel-title">Mastery Selection</h3>
          <span class="badge tabular" :class="usedMastery > masteryCap ? 'badge-crimson' : 'badge-gold'">
            {{ usedMastery }} / {{ masteryCap }}
          </span>
        </div>
        <div class="panel-body">
          <div class="m-cap-track">
            <div class="m-cap-fill" :class="{ over: usedMastery > masteryCap }" :style="{ width: Math.min(100, (usedMastery / masteryCap) * 100) + '%' }"></div>
          </div>

          <div class="mastery-cards">
            <div
              v-for="m in activeMasteries"
              :key="m.key"
              class="m-card"
              :class="{ selected: (mLevels[m.key] || 0) > 0 }"
            >
              <div class="mc-top">
                <img
                  :src="(mLevels[m.key] || 0) > 0 ? m.focusIcon : m.icon"
                  :alt="m.name"
                  class="mc-icon"
                  @error="(e) => onImgFallback(e, m.icon)"
                />
                <div style="flex: 1; min-width: 0">
                  <div class="mc-name">
                    {{ m.name }}
                    <span v-if="isLinkedElement(m.key)" class="badge-linked">Linked (1× Cap)</span>
                  </div>
                  <div class="mc-role">{{ m.role }}</div>
                </div>
                <strong class="tabular text-gold">{{ mLevels[m.key] || 0 }}</strong>
              </div>
              <div class="mc-controls">
                <input
                  type="range"
                  min="0"
                  max="130"
                  :value="mLevels[m.key] || 0"
                  @input="(e) => setMastery(m.key, Number((e.target as HTMLInputElement).value))"
                />
                <div class="mc-btns">
                  <button @click="setMastery(m.key, 0)">0</button>
                  <button @click="setMastery(m.key, 130)">MAX</button>
                </div>
              </div>
            </div>
          </div>
        </div>
      </section>

      <!-- STR/INT Stat Allocator & Projections -->
      <aside class="planner-side">
        <section class="panel-ornate">
          <div class="panel-header">
            <h3 class="panel-title">STR / INT Allocator (Lv. 130)</h3>
            <span class="badge badge-cyan tabular">149 Base + 387 Pts</span>
          </div>
          <div class="panel-body">
            <div class="preset-row">
              <button v-for="pr in presets" :key="pr.label" class="preset-btn" :class="{ active: strAlloc === pr.str }" @click="strAlloc = pr.str">
                {{ pr.label }}
              </button>
            </div>

            <div class="slider-box">
              <div class="sb-nums">
                <div><span class="lbl">STR</span><strong class="tabular" style="color: #fb923c">{{ finalStr }}</strong></div>
                <div style="text-align: right"><span class="lbl">INT</span><strong class="tabular" style="color: #60a5fa">{{ finalInt }}</strong></div>
              </div>
              <input v-model.number="strAlloc" type="range" min="0" :max="ALLOCATABLE" class="stat-slider" />
              <div class="sb-sub">
                <span>+{{ strAlloc }} STR</span>
                <span>+{{ ALLOCATABLE - strAlloc }} INT</span>
              </div>
            </div>

            <!-- Projected HP / MP -->
            <div class="proj-bar hp">
              <div class="pb-lbl"><span>Projected HP</span><strong class="tabular">{{ formatNumber(projHp) }}</strong></div>
              <div class="pb-fill" :style="{ width: Math.min(100, (projHp / 85000) * 100) + '%' }"></div>
            </div>
            <div class="proj-bar mp">
              <div class="pb-lbl"><span>Projected MP</span><strong class="tabular">{{ formatNumber(projMp) }}</strong></div>
              <div class="pb-fill" :style="{ width: Math.min(100, (projMp / 85000) * 100) + '%' }"></div>
            </div>
          </div>
        </section>

        <!-- Build Summary & Notes -->
        <section class="panel-ornate">
          <div class="panel-header"><h3 class="panel-title">Build Recommendation</h3></div>
          <div class="panel-body build-notes">
            <div class="bn-pill"><span class="bn-k">Archetype</span><strong>{{ archetype }}</strong></div>
            <div class="bn-pill"><span class="bn-k">Armor</span><strong>{{ recArmor }}</strong></div>
            <div class="bn-pill"><span class="bn-k">Weapon</span><strong>{{ recWeapon }}</strong></div>
            <p class="bn-desc">{{ buildTip }}</p>
            <button class="btn btn-obsidian btn-sm" @click="resetBuild" style="width: 100%">Reset Build</button>
          </div>
        </section>
      </aside>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, reactive, ref } from 'vue'
import { Compass } from 'lucide-vue-next'
import { formatNumber, onImgFallback } from '@/utils/format'

const BASE_STAT = 149
const ALLOCATABLE = 387

const race = ref<'china' | 'europe'>('china')
const strAlloc = ref(ALLOCATABLE)

const chinaMasteries = [
  { key: 'sword', name: 'Bicheon', role: 'Sword / Blade', icon: '/assets/images/sro/skillmastery/china/mastery_sword.png', focusIcon: '/assets/images/sro/skillmastery/china/mastery_sword_focus.png' },
  { key: 'spear', name: 'Heuksal', role: 'Spear / Glaive', icon: '/assets/images/sro/skillmastery/china/mastery_spear.png', focusIcon: '/assets/images/sro/skillmastery/china/mastery_spear_focus.png' },
  { key: 'bow', name: 'Pacheon', role: 'Bow / Archery', icon: '/assets/images/sro/skillmastery/china/mastery_bow.png', focusIcon: '/assets/images/sro/skillmastery/china/mastery_bow_focus.png' },
  { key: 'cold', name: 'Cold', role: 'Frost / Defense', icon: '/assets/images/sro/skillmastery/china/mastery_cold.png', focusIcon: '/assets/images/sro/skillmastery/china/mastery_cold_focus.png' },
  { key: 'lightning', name: 'Lightning', role: 'Speed / Mag', icon: '/assets/images/sro/skillmastery/china/mastery_lightning.png', focusIcon: '/assets/images/sro/skillmastery/china/mastery_lightning_focus.png' },
  { key: 'fire', name: 'Fire', role: 'Phy / Burn', icon: '/assets/images/sro/skillmastery/china/mastery_fire.png', focusIcon: '/assets/images/sro/skillmastery/china/mastery_fire_focus.png' },
  { key: 'water', name: 'Force', role: 'Heal / Debuff', icon: '/assets/images/sro/skillmastery/china/mastery_water.png', focusIcon: '/assets/images/sro/skillmastery/china/mastery_water_focus.png' },
  { key: 'gigong', name: 'Gigong', role: 'Qi / Support', icon: '/assets/images/sro/skillmastery/china/mastery_gigong.png', focusIcon: '/assets/images/sro/skillmastery/china/mastery_gigong_focus.png' }
]

const europeMasteries = [
  { key: 'warrior', name: 'Warrior', role: 'Tank / 2H / Axes', icon: '/assets/images/sro/skillmastery/europe/eu_warrior.png', focusIcon: '/assets/images/sro/skillmastery/europe/eu_warrior_focus.png' },
  { key: 'rog', name: 'Rogue', role: 'Dagger / Crossbow', icon: '/assets/images/sro/skillmastery/europe/eu_rog.png', focusIcon: '/assets/images/sro/skillmastery/europe/eu_rog_focus.png' },
  { key: 'wizard', name: 'Wizard', role: 'High Burst Mage', icon: '/assets/images/sro/skillmastery/europe/eu_wizard.png', focusIcon: '/assets/images/sro/skillmastery/europe/eu_wizard_focus.png' },
  { key: 'warlock', name: 'Warlock', role: 'DOT / Debuff', icon: '/assets/images/sro/skillmastery/europe/eu_warlock.png', focusIcon: '/assets/images/sro/skillmastery/europe/eu_warlock_focus.png' },
  { key: 'bard', name: 'Bard', role: 'Speed / Buffs', icon: '/assets/images/sro/skillmastery/europe/eu_bard.png', focusIcon: '/assets/images/sro/skillmastery/europe/eu_bard_focus.png' },
  { key: 'cleric', name: 'Cleric', role: 'Heals / Bless', icon: '/assets/images/sro/skillmastery/europe/eu_cleric.png', focusIcon: '/assets/images/sro/skillmastery/europe/eu_cleric_focus.png' }
]

const ELEMENTAL_KEYS = ['cold', 'lightning', 'fire'] as const
const mLevels = reactive<Record<string, number>>({ sword: 130, cold: 130, lightning: 130, fire: 130 })

const presets = [
  { label: 'Pure STR', str: ALLOCATABLE },
  { label: 'Pure INT', str: 0 },
  { label: 'Hybrid 1:7', str: Math.round(ALLOCATABLE * (1 / 8)) },
  { label: 'Hybrid 1:8', str: Math.round(ALLOCATABLE * (1 / 9)) },
  { label: 'Hybrid 1:9', str: Math.round(ALLOCATABLE * (1 / 10)) }
]

const activeMasteries = computed(() => (race.value === 'china' ? chinaMasteries : europeMasteries))
const masteryCap = computed(() => 260)
const isLinkedElement = (key: string) =>
  race.value === 'china' && (ELEMENTAL_KEYS as readonly string[]).includes(key)
const usedMastery = computed(() => {
  if (race.value === 'china') {
    const eleMax = Math.max(mLevels.cold || 0, mLevels.lightning || 0, mLevels.fire || 0)
    const others = activeMasteries.value
      .filter((m) => !(ELEMENTAL_KEYS as readonly string[]).includes(m.key))
      .reduce((sum, m) => sum + Number(mLevels[m.key] || 0), 0)
    return eleMax + others
  }
  return activeMasteries.value.reduce((sum, m) => sum + Number(mLevels[m.key] || 0), 0)
})

const finalStr = computed(() => BASE_STAT + strAlloc.value)
const finalInt = computed(() => BASE_STAT + (ALLOCATABLE - strAlloc.value))
const projHp = computed(() => Math.round(finalStr.value * 112 + finalInt.value * 18 + 6400))
const projMp = computed(() => Math.round(finalInt.value * 118 + finalStr.value * 14 + 5200))

const archetype = computed(() => {
  if (strAlloc.value === ALLOCATABLE) return 'Pure STR Bruiser'
  if (strAlloc.value === 0) return 'Pure INT Nuker'
  return `Hybrid (${Math.round((strAlloc.value / ALLOCATABLE) * 100)}% STR)`
})
const recArmor = computed(() => {
  if (race.value === 'china') return strAlloc.value > 250 ? 'Protector / Heavy' : 'Garment (Snow Shield)'
  return strAlloc.value > 250 ? 'Heavy / Light Armor' : 'Robe (Fast Cast)'
})
const recWeapon = computed(() => {
  const top = [...activeMasteries.value].sort((a, b) => (mLevels[b.key] || 0) - (mLevels[a.key] || 0))[0]
  return top && (mLevels[top.key] || 0) > 0 ? top.role : 'Pick a Mastery'
})
const buildTip = computed(() => {
  if (race.value === 'china') {
    return strAlloc.value === 0
      ? 'Pure INT shines in unique hunting and Fortress War AoE. Pair with Cold Snow Shield and Garment for survivability.'
      : 'Chinese 260 mastery cap links Cold, Lightning & Fire into one shared elemental slot — max any weapon tree plus all 3 elements together!'
  }
  return strAlloc.value === 0
    ? 'Wizard/Cleric or Warlock/Cleric dominates party grinding and raids. Use Bless Spell strategically in duels.'
    : 'Warrior/Cleric and Rogue/Cleric anchor Veyra Fortress Wars with massive physical burst and crowd control.'
})

function switchRace(next: 'china' | 'europe') {
  race.value = next
  for (const k of Object.keys(mLevels)) delete mLevels[k]
  if (next === 'china') {
    mLevels.sword = 130
    mLevels.cold = 130
    mLevels.lightning = 130
    mLevels.fire = 130
  } else {
    mLevels.warrior = 130
    mLevels.cleric = 130
  }
}

function setMastery(key: string, val: number) {
  const clamped = Math.max(0, Math.min(130, val))
  if (isLinkedElement(key)) {
    mLevels.cold = clamped
    mLevels.lightning = clamped
    mLevels.fire = clamped
  } else {
    mLevels[key] = clamped
  }
}

function resetBuild() {
  for (const k of Object.keys(mLevels)) delete mLevels[k]
  strAlloc.value = ALLOCATABLE
}
</script>

<style scoped>
.race-switch { display: flex; justify-content: center; gap: 14px; margin-bottom: 24px; flex-wrap: wrap; }
.race-switch button {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 12px 22px;
  border-radius: 12px;
  background: rgba(11,15,26,0.82);
  border: 1px solid rgba(255,255,255,0.12);
  cursor: pointer;
  transition: 0.2s;
  text-align: left;
}
.race-switch img { width: 32px; height: 32px; object-fit: contain; }
.race-switch strong { display: block; font-family: var(--font-display); font-size: 14px; color: #f4f1ea; }
.race-switch small { display: block; font-size: 11px; color: var(--text-muted); }
.race-switch button.active {
  border-color: var(--gold-200);
  background: rgba(217,164,65,0.14);
  box-shadow: var(--shadow-gold);
}

.planner-grid { display: grid; grid-template-columns: 1.45fr 1fr; gap: 20px; align-items: start; }
.planner-side { display: flex; flex-direction: column; gap: 20px; }

.m-cap-track { height: 10px; border-radius: 99px; background: rgba(255,255,255,0.08); overflow: hidden; margin-bottom: 16px; }
.m-cap-fill { height: 100%; background: linear-gradient(90deg, #b07f28, #f5d487); transition: width 0.2s ease; }
.m-cap-fill.over { background: linear-gradient(90deg, #dc2626, #f87171); }

.mastery-cards { display: grid; grid-template-columns: repeat(auto-fill, minmax(230px, 1fr)); gap: 12px; }
.m-card {
  padding: 12px;
  border-radius: 9px;
  background: rgba(6,9,16,0.75);
  border: 1px solid rgba(255,255,255,0.08);
  transition: 0.2s;
}
.m-card.selected { border-color: rgba(217,164,65,0.55); background: rgba(217,164,65,0.06); }
.mc-top { display: flex; align-items: center; gap: 10px; margin-bottom: 9px; }
.mc-icon { width: 38px; height: 38px; border-radius: 6px; object-fit: cover; border: 1px solid rgba(255,255,255,0.16); }
.mc-name { font-weight: 700; font-size: 13.5px; color: #f4f1ea; display: flex; align-items: center; gap: 6px; flex-wrap: wrap; }
.badge-linked {
  font-size: 9.5px;
  font-weight: 700;
  padding: 1px 6px;
  border-radius: 999px;
  background: rgba(76, 201, 240, 0.16);
  border: 1px solid rgba(76, 201, 240, 0.45);
  color: #67e8f9;
  letter-spacing: 0.03em;
}
.mc-role { font-size: 11px; color: var(--text-muted); }
.mc-controls { display: flex; align-items: center; gap: 8px; }
.mc-controls input[type='range'] { flex: 1; accent-color: #d9a441; }
.mc-btns { display: flex; gap: 4px; }
.mc-btns button {
  padding: 2px 7px;
  border-radius: 4px;
  border: 1px solid rgba(255,255,255,0.14);
  background: transparent;
  font-size: 10px;
  font-weight: 700;
  color: var(--text-secondary);
  cursor: pointer;
}
.mc-btns button:hover { border-color: var(--gold-200); color: var(--gold-200); }

.preset-row { display: flex; flex-wrap: wrap; gap: 6px; margin-bottom: 16px; }
.preset-btn {
  padding: 5px 10px;
  border-radius: 999px;
  border: 1px solid rgba(255,255,255,0.12);
  background: transparent;
  font-size: 11px;
  font-weight: 600;
  color: var(--text-secondary);
  cursor: pointer;
}
.preset-btn.active { background: linear-gradient(135deg, #f5d487, #d9a441); color: #0b0d14; border-color: #fff0c2; }

.slider-box { margin-bottom: 18px; }
.sb-nums { display: flex; justify-content: space-between; margin-bottom: 6px; }
.sb-nums .lbl { display: block; font-size: 10px; color: var(--text-muted); letter-spacing: 0.1em; }
.sb-nums strong { font-family: var(--font-display); font-size: 24px; }
.stat-slider { width: 100%; accent-color: #f5d487; }
.sb-sub { display: flex; justify-content: space-between; font-size: 11.5px; color: var(--text-muted); margin-top: 3px; }

.proj-bar {
  position: relative;
  height: 30px;
  border-radius: 6px;
  background: rgba(0,0,0,0.55);
  border: 1px solid rgba(255,255,255,0.1);
  overflow: hidden;
  margin-bottom: 9px;
}
.pb-lbl { position: relative; z-index: 2; height: 100%; display: flex; justify-content: space-between; align-items: center; padding: 0 11px; font-size: 12.5px; text-shadow: 0 1px 3px #000; }
.pb-fill { position: absolute; top: 0; left: 0; bottom: 0; z-index: 1; transition: width 0.25s ease; }
.proj-bar.hp .pb-fill { background: linear-gradient(90deg, #7f1d1d, #ef4444); }
.proj-bar.mp .pb-fill { background: linear-gradient(90deg, #1e3a8a, #3b82f6); }

.build-notes { display: flex; flex-direction: column; gap: 10px; }
.bn-pill { display: flex; justify-content: space-between; font-size: 13px; border-bottom: 1px solid rgba(255,255,255,0.06); padding-bottom: 7px; }
.bn-k { color: var(--text-muted); }
.bn-desc { font-size: 13px; color: var(--text-secondary); line-height: 1.55; margin: 4px 0 8px; }

@media (max-width: 960px) { .planner-grid { grid-template-columns: 1fr; } }
</style>
