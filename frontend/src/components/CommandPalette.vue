<template>
  <Teleport to="body">
    <Transition name="fade">
      <div v-if="open" class="cp-backdrop" @click.self="close">
        <div class="cp-modal">
          <!-- Search Input -->
          <div class="cp-search-bar">
            <Search :size="18" class="text-gold" />
            <input
              ref="inputRef"
              v-model="query"
              type="text"
              class="cp-input"
              :placeholder="t('veyra.palette.placeholder')"
              @keydown.down.prevent="move(1)"
              @keydown.up.prevent="move(-1)"
              @keydown.enter.prevent="selectActive"
              @keydown.esc.prevent="close"
            />
            <kbd class="cp-kbd">ESC</kbd>
          </div>

          <!-- Results List -->
          <div class="cp-body">
            <div v-if="loading" class="cp-loading">{{ t('veyra.palette.searching') }}</div>

            <template v-if="items.length">
              <div v-for="(group, gName) in grouped" :key="gName" class="cp-group">
                <div class="cp-group-title">{{ gName }}</div>
                <button
                  v-for="entry in group"
                  :key="entry.uid"
                  class="cp-item"
                  :class="{ active: activeIdx === entry.flatIdx }"
                  @mouseenter="activeIdx = entry.flatIdx"
                  @click="go(entry.to)"
                >
                  <component :is="entry.icon" :size="15" class="cp-ico" />
                  <div class="cp-text">
                    <span class="cp-title">{{ entry.label }}</span>
                    <span v-if="entry.sub" class="cp-sub">{{ entry.sub }}</span>
                  </div>
                  <ArrowRight :size="13" class="cp-arrow" />
                </button>
              </div>
            </template>

            <div v-else class="cp-empty">No matches for "{{ query }}".</div>
          </div>

          <div class="cp-footer">
            <span><kbd>↑</kbd><kbd>↓</kbd> {{ t('veyra.palette.navigate') }}</span>
            <span><kbd>Enter</kbd> {{ t('veyra.palette.open') }}</span>
            <span><kbd>Ctrl</kbd>+<kbd>K</kbd> {{ t('veyra.palette.toggle') }}</span>
          </div>
        </div>
      </div>
    </Transition>
  </Teleport>
</template>

<script setup lang="ts">
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import {
  ArrowRight,
  Compass,
  Crosshair,
  Download,
  Flame,
  Search,
  Shield,
  Skull,
  Sparkles,
  Swords,
  Trophy,
  User
} from 'lucide-vue-next'
import { api } from '@/api/client'
import { pick } from '@/utils/format'

const router = useRouter()
const { t } = useI18n()
const open = ref(false)
const query = ref('')
const loading = ref(false)
const activeIdx = ref(0)
const inputRef = ref<HTMLInputElement | null>(null)

const searchResults = ref<{ players: any[]; guilds: any[] }>({
  players: [],
  guilds: []
})

let timer: number | null = null

const quickLinks = [
  { label: 'Hall of Fame (Rankings)', sub: 'Top players, guilds, unions & jobs', to: '/ranking', icon: Trophy },
  { label: 'Unique Tracker', sub: 'Live world boss board & top hunters', to: '/uniques', icon: Skull },
  { label: 'Alchemy Lab & Simulator', sub: 'Live +1..+15 rates & forge sim', to: '/alchemy', icon: Flame },
  { label: 'Compare Warriors', sub: 'Side-by-side gear & stat duel', to: '/compare', icon: Swords },
  { label: 'Drop Tracker', sub: 'Item → Mob & Mob → Item lookup', to: '/drop-tracker', icon: Crosshair },
  { label: 'Build & Mastery Planner', sub: 'Cap 130 CH/EU stat calculator', to: '/build-planner', icon: Compass },
  { label: 'Game Features', sub: 'Cap 130 Veyra showcase', to: '/features', icon: Sparkles },
  { label: 'Download Client', sub: 'Mirrors, specs & install guide', to: '/download', icon: Download }
]

interface FlatEntry {
  uid: string
  group: string
  label: string
  sub?: string
  to: string
  icon: any
  flatIdx: number
}

const items = computed<FlatEntry[]>(() => {
  const out: FlatEntry[] = []
  let idx = 0
  const q = query.value.trim().toLowerCase()

  for (const p of searchResults.value.players.slice(0, 5)) {
    const name = pick(p, ['name', 'Name', 'charName', 'CharName'], '')
    if (!name) continue
    out.push({
      uid: 'p-' + name,
      group: 'Players',
      label: name,
      sub: `Lv. ${pick(p, ['level', 'Level'], '?')} • ${pick(p, ['guild', 'Guild', 'guildName', 'GuildName'], 'Independent')}`,
      to: '/ranking/player/' + encodeURIComponent(name),
      icon: User,
      flatIdx: idx++
    })
  }

  for (const g of searchResults.value.guilds.slice(0, 4)) {
    const name = pick(g, ['name', 'Name', 'guildName', 'GuildName'], '')
    if (!name) continue
    out.push({
      uid: 'g-' + name,
      group: 'Guilds',
      label: name,
      sub: `Lv. ${pick(g, ['level', 'Level'], 1)} • ${pick(g, ['memberCount', 'MemberCount', 'members', 'Members'], 0)} members`,
      to: '/ranking/guild/' + encodeURIComponent(name),
      icon: Shield,
      flatIdx: idx++
    })
  }

  const matchedLinks = q
    ? quickLinks.filter((l) => l.label.toLowerCase().includes(q) || l.sub.toLowerCase().includes(q))
    : quickLinks

  for (const l of matchedLinks) {
    out.push({
      uid: 'q-' + l.to,
      group: 'Quick Jump',
      label: l.label,
      sub: l.sub,
      to: l.to,
      icon: l.icon,
      flatIdx: idx++
    })
  }

  return out
})

const grouped = computed(() => {
  const map: Record<string, FlatEntry[]> = {}
  for (const entry of items.value) {
    if (!map[entry.group]) map[entry.group] = []
    map[entry.group].push(entry)
  }
  return map
})

function openPalette() {
  open.value = true
  activeIdx.value = 0
  nextTick(() => inputRef.value?.focus())
}
function close() {
  open.value = false
}
function move(delta: number) {
  if (!items.value.length) return
  activeIdx.value = (activeIdx.value + delta + items.value.length) % items.value.length
}
function selectActive() {
  const target = items.value[activeIdx.value]
  if (target) go(target.to)
}
function go(to: string) {
  close()
  router.push(to)
}

watch(query, (val) => {
  activeIdx.value = 0
  if (timer) clearTimeout(timer)
  const q = val.trim()
  if (q.length < 2) {
    searchResults.value = { players: [], guilds: [] }
    return
  }
  timer = window.setTimeout(async () => {
    loading.value = true
    try {
      const res = await api.quickSearch(q)
      const d = res?.data ?? res?.Data ?? res ?? {}
      searchResults.value = {
        players: pick<any[]>(d, ['players', 'Players', 'characters', 'Characters'], []) || [],
        guilds: pick<any[]>(d, ['guilds', 'Guilds'], []) || []
      }
    } catch {
      searchResults.value = { players: [], guilds: [] }
    } finally {
      loading.value = false
    }
  }, 240)
})

function onGlobalKey(e: KeyboardEvent) {
  if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
    e.preventDefault()
    if (open.value) close()
    else openPalette()
  }
}

function onOpenEvent() {
  openPalette()
}

onMounted(() => {
  window.addEventListener('keydown', onGlobalKey)
  window.addEventListener('veyra:open-palette', onOpenEvent)
})
onBeforeUnmount(() => {
  window.removeEventListener('keydown', onGlobalKey)
  window.removeEventListener('veyra:open-palette', onOpenEvent)
})
</script>

<style scoped>
.cp-backdrop {
  position: fixed;
  inset: 0;
  z-index: 5000;
  background: rgba(3, 5, 10, 0.92);
  display: flex;
  justify-content: center;
  align-items: flex-start;
  padding: 90px 18px 24px;
}
.cp-modal {
  width: 100%;
  max-width: 620px;
  border-radius: 14px;
  background: linear-gradient(180deg, #12192b, #090d16);
  border: 1px solid rgba(217, 164, 65, 0.48);
  box-shadow: 0 32px 90px rgba(0, 0, 0, 0.85), 0 0 42px rgba(217, 164, 65, 0.16);
  overflow: hidden;
}
.cp-search-bar {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 15px 18px;
  border-bottom: 1px solid rgba(217, 164, 65, 0.18);
}
.cp-input {
  flex: 1;
  background: transparent;
  border: 0;
  outline: none;
  color: #fff6dc;
  font-size: 15px;
}
.cp-input::placeholder { color: var(--text-muted); }
.cp-kbd {
  font-size: 10px;
  padding: 3px 6px;
  border-radius: 4px;
  background: rgba(255,255,255,0.08);
  color: var(--text-muted);
  border: 1px solid rgba(255,255,255,0.12);
}

.cp-body { max-height: 400px; overflow-y: auto; padding: 10px; }
.cp-loading { padding: 10px 12px; font-size: 12.5px; color: var(--gold-200); }
.cp-group { margin-bottom: 10px; }
.cp-group-title {
  font-family: var(--font-display);
  font-size: 10px;
  letter-spacing: 0.16em;
  text-transform: uppercase;
  color: var(--text-muted);
  padding: 6px 10px 4px;
}
.cp-item {
  width: 100%;
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 10px 12px;
  border-radius: 8px;
  border: 0;
  background: transparent;
  cursor: pointer;
  text-align: left;
  color: var(--text-secondary);
  transition: background 0.14s ease, color 0.14s ease;
}
.cp-item.active,
.cp-item:hover {
  background: rgba(217, 164, 65, 0.16);
  color: #fff6dc;
}
.cp-ico { color: var(--gold-200); flex-shrink: 0; }
.cp-text { flex: 1; min-width: 0; display: flex; flex-direction: column; }
.cp-title { font-weight: 600; font-size: 13.5px; }
.cp-sub { font-size: 11.5px; color: var(--text-muted); }
.cp-arrow { opacity: 0.45; }
.cp-item.active .cp-arrow { opacity: 1; color: var(--gold-200); }
.cp-empty { text-align: center; padding: 30px; color: var(--text-muted); font-size: 13.5px; }

.cp-footer {
  display: flex;
  gap: 18px;
  padding: 10px 16px;
  border-top: 1px solid rgba(255,255,255,0.06);
  background: rgba(0,0,0,0.28);
  font-size: 11px;
  color: var(--text-muted);
}
.cp-footer kbd {
  padding: 1px 5px;
  border-radius: 3px;
  background: rgba(255,255,255,0.08);
  margin: 0 2px;
}
</style>
