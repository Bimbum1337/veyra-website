<template>
  <div class="page-section container">
    <div class="page-header">
      <div class="page-eyebrow"><Flame :size="13" /> {{ t('veyra.alchemy.eyebrow') }}</div>
      <h1 class="page-title">{{ t('veyra.alchemy.title') }}</h1>
      <p class="page-subtitle">{{ t('veyra.alchemy.subtitle') }}</p>
    </div>

    <!-- INTERACTIVE FORGE SIMULATOR -->
    <div class="forge-layout">
      <section class="panel-ornate forge-stage" :class="burstClass">
        <div class="panel-header">
          <h3 class="panel-title"><Sparkles :size="15" /> {{ t('veyra.alchemy.simTitle') }}</h3>
          <button class="btn btn-obsidian btn-sm" @click="resetSim">
            <RotateCcw :size="13" /> {{ t('veyra.alchemy.reset') }}
          </button>
        </div>

        <div class="panel-body">
          <!-- Controls -->
          <div class="sim-controls">
            <div class="form-group" style="margin: 0">
              <label class="form-label">{{ t('veyra.alchemy.category') }}</label>
              <select v-model="category" class="select">
                <option value="Weapon">Weapon</option>
                <option value="Armor">Armor</option>
                <option value="Accessory">Accessory</option>
              </select>
            </div>
            <div class="form-group" style="margin: 0">
              <label class="form-label">{{ t('veyra.alchemy.degree') }}</label>
              <select v-model="degree" class="select">
                <option value="11DG">11DG</option>
                <option value="12DG">12DG</option>
                <option value="13DG">13DG</option>
                <option value="14DG">14DG</option>
              </select>
            </div>
          </div>

          <!-- Forge Anvil Display -->
          <div class="anvil-stage">
            <div class="anvil-ring" :class="burstClass"></div>
            <div class="anvil-core" :class="plusTierClass">
              <img :src="categoryIcon" :alt="category" class="anvil-icon" @error="(e) => onImgFallback(e)" />
              <img v-if="plus >= 8" src="/assets/images/seal.gif" class="anvil-seal" alt="Seal" />
              <span class="anvil-plus tabular">+{{ plus }}</span>
            </div>
            <div class="anvil-title font-display">
              {{ degree }} Mythic {{ category }} <span class="text-gold">(+{{ plus }})</span>
            </div>
            <div class="anvil-chance">
              Next Step (<strong>+{{ plus + 1 }}</strong>):
              <strong class="tabular" :class="nextRate >= 40 ? 'rate-ok' : nextRate >= 15 ? 'rate-mid' : 'rate-low'">
                {{ plus >= 15 ? 'MAX' : nextRate.toFixed(1) + '%' }}
              </strong>
              <span v-if="toggles.lucky" class="badge badge-cyan" style="margin-left: 6px">+Lucky</span>
              <span v-if="toggles.enhancer" class="badge badge-violet" style="margin-left: 4px">+Enhancer</span>
            </div>
            <div v-if="lastOutcome" class="outcome-banner" :class="lastOutcome.ok ? 'ok' : 'fail'">
              {{ lastOutcome.text }}
            </div>
          </div>

          <!-- Additive Toggles -->
          <div class="toggle-grid">
            <button
              v-for="tg in toggleDefs"
              :key="tg.key"
              type="button"
              class="tg-pill"
              :class="{ active: toggles[tg.key] }"
              @click="toggles[tg.key] = !toggles[tg.key]"
            >
              <span class="tg-dot"></span>
              <div>
                <strong>{{ tg.label }}</strong>
                <small>{{ tg.hint }}</small>
              </div>
            </button>
          </div>

          <!-- FUSE Button -->
          <button
            class="btn btn-gold btn-lg fuse-btn"
            :disabled="forging || plus >= 15"
            @click="fuse"
          >
            <Flame :size="18" /> {{ plus >= 15 ? 'Maximum +15 Forged!' : forging ? 'Fusing...' : `FUSE TO +${plus + 1}` }}
          </button>

          <!-- Live Stats & Material Tally -->
          <div class="tally-grid">
            <div class="tally-box"><span>Attempts</span><strong class="tabular">{{ stats.attempts }}</strong></div>
            <div class="tally-box"><span>Success</span><strong class="tabular" style="color: #6ee7b7">{{ stats.success }}</strong></div>
            <div class="tally-box"><span>Failures</span><strong class="tabular" style="color: #fca5a5">{{ stats.fail }}</strong></div>
            <div class="tally-box"><span>Peak +Plus</span><strong class="tabular text-gold">+{{ stats.peak }}</strong></div>
          </div>

          <div class="cost-row">
            <span>Elixirs: <strong class="tabular text-gold">{{ costs.elixirs }}</strong></span>
            <span>Lucky Powders: <strong class="tabular text-gold">{{ costs.powders }}</strong></span>
            <span>Astrals: <strong class="tabular" style="color: #7dd3fc">{{ costs.astrals }}</strong></span>
            <span>Immortals: <strong class="tabular" style="color: #d8b4fe">{{ costs.immortals }}</strong></span>
            <span>Proof Stones: <strong class="tabular" style="color: #fde68a">{{ costs.proofs }}</strong></span>
          </div>
        </div>
      </section>

      <!-- Streak Log -->
      <aside class="panel-ornate">
        <div class="panel-header"><h3 class="panel-title"><History :size="15" /> Forge Session Log</h3></div>
        <div class="panel-body log-scroll">
          <div v-if="logs.length" class="sim-logs">
            <div v-for="(l, i) in logs" :key="i" class="sim-log-row" :class="l.ok ? 'ok' : 'fail'">
              <span class="sl-badge">{{ l.ok ? 'OK' : 'FAIL' }}</span>
              <span class="sl-msg">{{ l.msg }}</span>
              <span class="sl-rate tabular">{{ l.rate }}%</span>
            </div>
          </div>
          <div v-else class="empty-state" style="padding: 40px 12px">
            Select your stones and press <strong>FUSE</strong> to simulate Veyra alchemy.
          </div>
        </div>
      </aside>
    </div>

    <!-- RATE TABLE -->
    <section class="panel-ornate" style="margin-top: 26px">
      <div class="panel-header">
        <h3 class="panel-title"><BarChart3 :size="15" /> Veyra +1 → +15 Alchemy Rate Table</h3>
        <span class="badge badge-gold">Lucky Powder Bonus: +{{ luckyBonus }}%</span>
      </div>
      <div class="panel-body">
        <div class="rate-table-grid">
          <div v-for="r in rateRows" :key="r.plus" class="rate-row">
            <div class="rr-plus font-display tabular">+{{ r.plus }}</div>
            <div class="rr-bar-wrap">
              <div class="rr-track">
                <div class="rr-base" :style="{ width: Math.min(100, r.base) + '%' }"></div>
                <div class="rr-lucky" :style="{ width: Math.min(100 - r.base, luckyBonus) + '%' }"></div>
              </div>
            </div>
            <div class="rr-val tabular">
              <strong>{{ r.base }}%</strong>
              <span class="rr-with">→ {{ Math.min(100, r.base + luckyBonus) }}% w/ Lucky</span>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- Protection & Special Stones Guide -->
    <div class="guide-grid" style="margin-top: 24px">
      <div v-for="g in stoneGuides" :key="g.title" class="panel-ornate guide-card">
        <component :is="g.icon" :size="22" class="text-gold" />
        <h3 class="font-display text-gold" style="margin: 8px 0 6px; font-size: 16px">{{ g.title }}</h3>
        <p style="margin: 0; font-size: 13px; color: var(--text-secondary); line-height: 1.55">{{ g.desc }}</p>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { BarChart3, Feather, Flame, History, RotateCcw, ShieldCheck, Sparkles, Wand2 } from 'lucide-vue-next'
import { api } from '@/api/client'
import { onImgFallback, pick } from '@/utils/format'

const { t } = useI18n()

const category = ref<'Weapon' | 'Armor' | 'Accessory'>('Weapon')
const degree = ref('13DG')
const plus = ref(0)
const forging = ref(false)
const burstClass = ref('')
const lastOutcome = ref<{ ok: boolean; text: string } | null>(null)
const luckyBonus = ref(8)
const enhancerBonus = ref(10)

const toggles = reactive({
  lucky: true,
  astral: false,
  immortal: false,
  enhancer: false,
  proof: false
})

const toggleDefs: { key: keyof typeof toggles; label: string; hint: string }[] = [
  { key: 'lucky', label: 'Lucky Powder', hint: '+Rate bonus' },
  { key: 'astral', label: 'Astral Stone', hint: 'Protects +4 floor' },
  { key: 'immortal', label: 'Immortal Stone', hint: 'Prevents destroy' },
  { key: 'enhancer', label: 'Enhancer Scroll', hint: 'Bonus success %' },
  { key: 'proof', label: 'Magic Proof', hint: 'Zero fail penalty' }
]

const defaultRates = [
  { plus: 1, base: 100 }, { plus: 2, base: 92 }, { plus: 3, base: 80 }, { plus: 4, base: 65 },
  { plus: 5, base: 50 }, { plus: 6, base: 38 }, { plus: 7, base: 28 }, { plus: 8, base: 20 },
  { plus: 9, base: 14 }, { plus: 10, base: 10 }, { plus: 11, base: 7 }, { plus: 12, base: 5 },
  { plus: 13, base: 3.5 }, { plus: 14, base: 2 }, { plus: 15, base: 1 }
]
const rateRows = ref<{ plus: number; base: number }[]>(defaultRates)

const stats = reactive({ attempts: 0, success: 0, fail: 0, peak: 0 })
const costs = reactive({ elixirs: 0, powders: 0, astrals: 0, immortals: 0, proofs: 0 })
const logs = ref<{ ok: boolean; msg: string; rate: string }[]>([])

const categoryIcon = computed(() => {
  const dg = degree.value.replace('DG', '')
  if (category.value === 'Armor') {
    if (dg === '11') return '/assets/images/sro/item/china/man_item/heavy_11_ba.png'
    return `/assets/images/sro/item/common/man_item/heavy_${dg}_ba.png`
  }
  if (category.value === 'Accessory') {
    if (dg === '11') return '/assets/images/sro/item/china/acc/ch_ring_11_set_b.png'
    return `/assets/images/sro/item/china/acc/ring_${dg}.png`
  }
  if (dg === '11') return '/assets/images/sro/item/china/weapon/ch_sword_11_set_b.png'
  return `/assets/images/sro/item/china/weapon/sword_${dg}.png`
})

const plusTierClass = computed(() => {
  if (plus.value >= 12) return 'tier-mythic'
  if (plus.value >= 9) return 'tier-sun'
  if (plus.value >= 6) return 'tier-moon'
  if (plus.value >= 3) return 'tier-star'
  return ''
})

const nextRate = computed(() => {
  const row = rateRows.value.find((r) => r.plus === plus.value + 1)
  if (!row) return 0
  let total = row.base
  if (toggles.lucky) total += luckyBonus.value
  if (toggles.enhancer) total += enhancerBonus.value
  return Math.min(100, Math.max(0.5, total))
})

const stoneGuides = [
  { icon: ShieldCheck, title: 'Astral & Immortal', desc: 'Astral Stones keep your item from resetting below +4 on failure. Immortal Stones prevent total item destruction above +5.' },
  { icon: Sparkles, title: 'Steady & Magic Proof', desc: 'Steady Stones protect durability loss during failed fuses. Magic Proof Stones preserve your exact +Plus level on a failed roll.' },
  { icon: Wand2, title: 'Wheel of Fate & Fortune', desc: 'Spin the Wheel of Fate & Fortune in-game for high-tier alchemy boosts, astral bundles, and rare cosmetic scrolls.' },
  { icon: Feather, title: 'Feather Pen Scrolls', desc: 'Use Feather Pen scrolls to re-roll item attributes and blue magic options safely without resetting your enhancement level.' }
]

function fuse() {
  if (forging.value || plus.value >= 15) return
  forging.value = true
  const rate = nextRate.value
  const targetPlus = plus.value + 1
  costs.elixirs++
  if (toggles.lucky) costs.powders++
  if (toggles.astral) costs.astrals++
  if (toggles.immortal) costs.immortals++
  if (toggles.proof) costs.proofs++

  window.setTimeout(() => {
    const roll = Math.random() * 100
    stats.attempts++
    if (roll <= rate) {
      plus.value = targetPlus
      stats.success++
      if (plus.value > stats.peak) stats.peak = plus.value
      burstClass.value = 'burst-ok'
      lastOutcome.value = { ok: true, text: `✦ SUCCESS! Forged to +${plus.value} (${rate.toFixed(1)}%)` }
      logs.value.unshift({ ok: true, msg: `+${targetPlus - 1} → +${targetPlus} succeeded!`, rate: rate.toFixed(1) })
    } else {
      stats.fail++
      burstClass.value = 'burst-fail'
      if (toggles.proof) {
        lastOutcome.value = { ok: false, text: `✖ Failed, but Magic Proof held +${plus.value}!` }
        logs.value.unshift({ ok: false, msg: `+${targetPlus} failed (Proof held +${plus.value})`, rate: rate.toFixed(1) })
      } else if (toggles.astral || toggles.immortal) {
        const floor = plus.value >= 4 ? 4 : 0
        const before = plus.value
        plus.value = floor
        lastOutcome.value = { ok: false, text: `✖ Failed! Astral/Immortal saved item at +${floor}.` }
        logs.value.unshift({ ok: false, msg: `+${before} failed → protected at +${floor}`, rate: rate.toFixed(1) })
      } else {
        const before = plus.value
        plus.value = 0
        lastOutcome.value = { ok: false, text: `✖ Failed! Item reset from +${before} → +0.` }
        logs.value.unshift({ ok: false, msg: `+${before} failed → reset to +0`, rate: rate.toFixed(1) })
      }
    }
    if (logs.value.length > 40) logs.value.pop()
    forging.value = false
    window.setTimeout(() => (burstClass.value = ''), 650)
  }, 260)
}

function resetSim() {
  plus.value = 0
  stats.attempts = 0
  stats.success = 0
  stats.fail = 0
  stats.peak = 0
  costs.elixirs = 0
  costs.powders = 0
  costs.astrals = 0
  costs.immortals = 0
  costs.proofs = 0
  logs.value = []
  lastOutcome.value = null
}

onMounted(async () => {
  try {
    const res = await api.alchemyRates()
    const d = res?.data ?? res?.Data ?? res ?? {}
    const rows = pick<any[]>(d, ['rates', 'Rates', 'steps', 'Steps', 'table', 'Table'], [])
    if (Array.isArray(rows) && rows.length) {
      rateRows.value = rows.map((r: any, idx: number) => ({
        plus: Number(pick(r, ['plus', 'Plus', 'level', 'Level', 'step', 'Step'], idx + 1)),
        base: Number(pick(r, ['baseChancePercent', 'BaseChancePercent', 'rate', 'Rate', 'baseRate', 'BaseRate', 'chance', 'Chance', 'percent', 'Percent'], 10))
      }))
      const firstPowder = Number(pick(rows[0], ['luckyPowderBonusPercent', 'LuckyPowderBonusPercent'], 0))
      if (firstPowder > 0) luckyBonus.value = firstPowder
    }
    const lb = Number(pick(d, ['luckyPowderBonus', 'LuckyPowderBonus', 'luckyBonus', 'LuckyBonus'], 0))
    if (lb > 0) luckyBonus.value = lb
    const eb = Number(pick(d, ['enhancerBonus', 'EnhancerBonus'], 0))
    if (eb > 0) enhancerBonus.value = eb
  } catch {
    // Keep accurate default Veyra Cap 130 rate curve
  }
})
</script>

<style scoped>
.forge-layout { display: grid; grid-template-columns: 1.45fr 1fr; gap: 20px; align-items: start; }
.sim-controls { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; margin-bottom: 18px; }

.anvil-stage {
  position: relative;
  text-align: center;
  padding: 28px 18px;
  border-radius: 12px;
  background: radial-gradient(circle at center, rgba(217, 164, 65, 0.14), rgba(6, 9, 16, 0.9) 68%);
  border: 1px solid rgba(217, 164, 65, 0.25);
  margin-bottom: 18px;
  overflow: hidden;
}
.anvil-ring {
  position: absolute;
  top: 50%;
  left: 50%;
  width: 140px;
  height: 140px;
  transform: translate(-50%, -62%);
  border-radius: 50%;
  border: 1px solid rgba(217, 164, 65, 0.28);
  pointer-events: none;
}
.forge-stage.burst-ok .anvil-stage { animation: flashGold 0.6s ease; }
.forge-stage.burst-fail .anvil-stage { animation: flashFail 0.55s ease; }
@keyframes flashGold {
  0% { box-shadow: inset 0 0 0 rgba(255, 209, 102, 0); }
  35% { box-shadow: inset 0 0 90px rgba(255, 209, 102, 0.55), 0 0 36px rgba(255, 209, 102, 0.45); }
  100% { box-shadow: none; }
}
@keyframes flashFail {
  0% { transform: translateX(0); }
  20% { transform: translateX(-6px); box-shadow: inset 0 0 80px rgba(239, 68, 68, 0.45); }
  45% { transform: translateX(6px); }
  70% { transform: translateX(-4px); }
  100% { transform: translateX(0); box-shadow: none; }
}

.anvil-core {
  position: relative;
  width: 84px;
  height: 84px;
  margin: 0 auto 14px;
  border-radius: 14px;
  background: #060910;
  border: 2px solid rgba(255,255,255,0.2);
  display: flex;
  align-items: center;
  justify-content: center;
  overflow: hidden;
}
.anvil-core.tier-star { border-color: #4cc9f0; box-shadow: 0 0 22px rgba(76,201,240,0.45); }
.anvil-core.tier-moon { border-color: #c77dff; box-shadow: 0 0 26px rgba(199,125,255,0.55); }
.anvil-core.tier-sun { border-color: #ffd166; box-shadow: 0 0 30px rgba(255,209,102,0.65); }
.anvil-core.tier-mythic { border-color: #fff6dc; box-shadow: 0 0 38px rgba(255,209,102,0.85), 0 0 60px rgba(199,125,255,0.5); }
.anvil-icon { width: 58px; height: 58px; object-fit: contain; position: relative; z-index: 2; }
.anvil-seal { position: absolute; inset: 0; width: 100%; height: 100%; mix-blend-mode: screen; opacity: 0.85; z-index: 3; }
.anvil-plus {
  position: absolute;
  bottom: 2px;
  right: 4px;
  z-index: 4;
  font-size: 13px;
  font-weight: 800;
  color: #fff6dc;
  background: rgba(0,0,0,0.82);
  padding: 0 5px;
  border-radius: 4px;
}
.anvil-title { font-size: 19px; color: #f4f1ea; }
.anvil-chance { font-size: 13.5px; color: var(--text-secondary); margin-top: 6px; }
.rate-ok { color: #6ee7b7; }
.rate-mid { color: #fde68a; }
.rate-low { color: #fca5a5; }

.outcome-banner {
  margin-top: 12px;
  padding: 8px 14px;
  border-radius: 7px;
  font-weight: 700;
  font-size: 13px;
  display: inline-block;
}
.outcome-banner.ok { background: rgba(16,185,129,0.18); color: #6ee7b7; border: 1px solid rgba(16,185,129,0.45); }
.outcome-banner.fail { background: rgba(239,68,68,0.18); color: #fca5a5; border: 1px solid rgba(239,68,68,0.45); }

.toggle-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(150px, 1fr)); gap: 8px; margin-bottom: 16px; }
.tg-pill {
  display: flex;
  align-items: center;
  gap: 9px;
  padding: 10px 11px;
  border-radius: 8px;
  background: rgba(255,255,255,0.03);
  border: 1px solid rgba(255,255,255,0.1);
  text-align: left;
  cursor: pointer;
  transition: 0.2s;
}
.tg-pill strong { display: block; font-size: 12px; color: #f4f1ea; }
.tg-pill small { display: block; font-size: 10.5px; color: var(--text-muted); }
.tg-dot { width: 9px; height: 9px; border-radius: 50%; background: #475569; flex-shrink: 0; }
.tg-pill.active { border-color: var(--gold-200); background: rgba(217,164,65,0.14); }
.tg-pill.active .tg-dot { background: #ffd166; box-shadow: 0 0 8px rgba(255,209,102,0.8); }

.fuse-btn { width: 100%; margin-bottom: 16px; }

.tally-grid { display: grid; grid-template-columns: repeat(4, 1fr); gap: 8px; margin-bottom: 12px; }
.tally-box { padding: 10px; border-radius: 8px; background: rgba(255,255,255,0.03); border: 1px solid rgba(255,255,255,0.06); text-align: center; }
.tally-box span { display: block; font-size: 10.5px; color: var(--text-muted); text-transform: uppercase; }
.tally-box strong { font-family: var(--font-display); font-size: 19px; }

.cost-row {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 14px;
  padding-top: 10px;
  border-top: 1px solid rgba(255,255,255,0.06);
  font-size: 12px;
  color: var(--text-secondary);
}

.log-scroll { max-height: 540px; overflow-y: auto; }
.sim-logs { display: flex; flex-direction: column; gap: 7px; }
.sim-log-row {
  display: flex;
  align-items: center;
  gap: 9px;
  padding: 8px 10px;
  border-radius: 7px;
  font-size: 12.5px;
  background: rgba(255,255,255,0.03);
}
.sim-log-row.ok { border-left: 3px solid #10b981; }
.sim-log-row.fail { border-left: 3px solid #ef4444; }
.sl-badge { font-size: 10px; font-weight: 800; min-width: 34px; }
.sim-log-row.ok .sl-badge { color: #6ee7b7; }
.sim-log-row.fail .sl-badge { color: #fca5a5; }
.sl-msg { flex: 1; }
.sl-rate { font-size: 11px; color: var(--text-muted); }

.rate-table-grid { display: flex; flex-direction: column; gap: 9px; }
.rate-row { display: grid; grid-template-columns: 54px 1fr 160px; gap: 14px; align-items: center; }
.rr-plus { font-weight: 800; color: var(--gold-200); }
.rr-track { height: 10px; border-radius: 99px; background: rgba(255,255,255,0.07); overflow: hidden; display: flex; }
.rr-base { height: 100%; background: linear-gradient(90deg, #b07f28, #f5d487); }
.rr-lucky { height: 100%; background: linear-gradient(90deg, #0284c7, #4cc9f0); }
.rr-val { font-size: 12.5px; text-align: right; }
.rr-with { font-size: 11px; color: var(--text-muted); margin-left: 5px; }

.guide-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(260px, 1fr)); gap: 16px; }
.guide-card { padding: 20px; }

@media (max-width: 960px) {
  .forge-layout { grid-template-columns: 1fr; }
  .tally-grid { grid-template-columns: repeat(2, 1fr); }
  .rate-row { grid-template-columns: 44px 1fr 110px; }
  .rr-with { display: none; }
}
</style>
