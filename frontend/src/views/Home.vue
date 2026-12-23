<template>
  <div class="home-page">
    <!-- FULL-BLEED ROTATING VEYRA HERO -->
    <section class="hero">
      <div
        v-for="(slide, idx) in heroSlides"
        :key="slide.img"
        class="hero-bg"
        :class="{ active: heroIdx === idx }"
        :style="{ backgroundImage: `url(${slide.img})` }"
      ></div>
      <div class="hero-vignette"></div>

      <div class="container hero-content">
        <div class="beta-banner">
          <Sparkles :size="14" />
          <span>{{ t('veyra.home.betaBanner') }}</span>
          <Sparkles :size="14" />
        </div>

        <img
          src="/assets/veyra/veyra_logo_text_1024w.png"
          alt="Veyra Online"
          class="hero-logo"
        />

        <p class="hero-tagline">
          {{ t('veyra.home.tagline') }}
        </p>

        <div class="hero-ctas">
          <router-link to="/download" class="btn btn-gold btn-lg">
            <Download :size="18" /> {{ t('veyra.home.playDownload') }}
          </router-link>
          <a :href="apkHref" download="VeyraOnline-latest.apk" class="btn btn-arcane btn-lg">
            <Smartphone :size="18" /> Download Android APK
          </a>
          <router-link v-if="!auth.isAuthenticated" to="/register" class="btn btn-obsidian btn-lg">
            <UserPlus :size="18" /> {{ t('veyra.home.createAccount') }}
          </router-link>
          <router-link v-else to="/dashboard" class="btn btn-obsidian btn-lg">
            <LayoutDashboard :size="18" /> {{ t('veyra.home.openDashboard') }}
          </router-link>
          <router-link to="/ranking" class="btn btn-arcane btn-lg">
            <Trophy :size="18" /> {{ t('veyra.home.hallOfFame') }}
          </router-link>
        </div>

        <!-- Quick Tool Pills -->
        <div class="hero-tools">
          <router-link to="/uniques"><Skull :size="12" /> Uniques</router-link>
          <router-link to="/alchemy"><Flame :size="12" /> Alchemy Lab</router-link>
          <router-link to="/compare"><Swords :size="12" /> Compare</router-link>
          <router-link to="/build-planner"><Shield :size="12" /> Build Planner</router-link>
        </div>

        <!-- Slide Switcher Dots -->
        <div class="hero-dots">
          <button
            v-for="(slide, idx) in heroSlides"
            :key="'dot-' + idx"
            class="hero-dot"
            :class="{ active: heroIdx === idx }"
            :aria-label="slide.label"
            @click="heroIdx = idx"
          >
            <span>{{ slide.label }}</span>
          </button>
        </div>

        <!-- Live Telemetry Strip -->
        <div class="telemetry-strip">
          <div class="tel-item">
            <span class="pulse-dot" :class="site.serverStatus.toLowerCase().includes('off') ? 'offline' : 'online'"></span>
            <div>
              <div class="tel-val tabular">{{ formatNumber(site.onlinePlayers) }}</div>
              <div class="tel-lbl">{{ t('veyra.home.onlinePlayers') }}</div>
            </div>
          </div>
          <div class="tel-sep"></div>
          <div class="tel-item">
            <Users :size="18" class="text-gold" />
            <div>
              <div class="tel-val tabular">{{ formatNumber(site.totalAccounts) }}</div>
              <div class="tel-lbl">{{ t('veyra.home.totalAccounts') }}</div>
            </div>
          </div>
          <div class="tel-sep"></div>
          <div class="tel-item">
            <Shield :size="18" class="text-gold" />
            <div>
              <div class="tel-val tabular">{{ formatNumber(site.totalGuilds) }}</div>
              <div class="tel-lbl">{{ t('veyra.home.totalGuilds') }}</div>
            </div>
          </div>
          <div class="tel-sep"></div>
          <div class="tel-item">
            <Crown :size="18" class="text-gold" />
            <div>
              <div class="tel-val">Cap {{ site.cap }}</div>
              <div class="tel-lbl">{{ site.raceMode }} Realm</div>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- 3-COLUMN SILKROAD PORTAL -->
    <section class="container portal-grid">
      <!-- LEFT COLUMN -->
      <aside class="portal-col">
        <!-- Fortress War Sovereignty -->
        <div class="panel-ornate">
          <div class="panel-header">
            <h3 class="panel-title"><Castle :size="15" /> {{ t('veyra.home.fortressTitle') }}</h3>
          </div>
          <div class="panel-body fw-list">
            <div v-for="fw in fortressRows" :key="fw.name" class="fw-row">
              <div class="fw-crest">
                <img v-if="fw.crest" :src="getGuildCrestUrl(fw.crest)" alt="Crest" />
                <Castle v-else :size="16" class="text-gold" />
              </div>
              <div class="fw-info">
                <div class="fw-name">{{ fw.name }}</div>
                <router-link v-if="fw.owner && fw.owner !== 'Unoccupied'" :to="'/ranking/guild/' + encodeURIComponent(fw.owner)" class="fw-owner">
                  {{ fw.owner }}
                </router-link>
                <span v-else class="fw-owner muted">{{ t('veyra.home.unoccupied') }}</span>
              </div>
              <span class="badge badge-gold" style="font-size: 10px">{{ fw.tax }}</span>
            </div>
          </div>
        </div>

        <!-- Quick Login / Account Widget -->
        <div class="panel-ornate">
          <div class="panel-header">
            <h3 class="panel-title"><KeyRound :size="15" /> {{ auth.isAuthenticated ? t('veyra.home.warriorAccount') : t('veyra.home.quickLogin') }}</h3>
          </div>
          <div class="panel-body">
            <template v-if="auth.isAuthenticated">
              <div class="quick-user">
                <div class="qu-name text-gradient-gold font-display">{{ auth.username }}</div>
                <div class="badge badge-gold" style="margin-top: 6px">{{ auth.displayRole }}</div>
              </div>
              <div style="display: flex; flex-direction: column; gap: 8px; margin-top: 14px">
                <router-link to="/dashboard" class="btn btn-gold btn-sm">User Dashboard</router-link>
                <router-link v-if="auth.isAdmin" to="/admin/dashboard" class="btn btn-obsidian btn-sm">GM Admin Panel</router-link>
                <button class="btn btn-danger btn-sm" @click="quickLogout">Sign Out</button>
              </div>
            </template>
            <form v-else @submit.prevent="quickLogin" class="ql-form">
              <input v-model="qlUser" type="text" class="input" placeholder="Username" required />
              <input v-model="qlPass" type="password" class="input" placeholder="Password" required />
              <button type="submit" class="btn btn-gold btn-sm" :disabled="qlBusy">
                {{ qlBusy ? 'Signing In...' : 'Enter Portal' }}
              </button>
              <div class="ql-links">
                <router-link to="/register">Register</router-link>
                <router-link to="/forgot-password">Forgot Password?</router-link>
              </div>
            </form>
          </div>
        </div>

        <!-- Live Streams -->
        <div class="panel-ornate">
          <div class="panel-header">
            <h3 class="panel-title"><Radio :size="15" /> {{ t('veyra.home.liveStreams') }}</h3>
          </div>
          <div class="panel-body">
            <div v-if="streams.length" class="stream-list">
              <a
                v-for="(st, i) in streams.slice(0, 4)"
                :key="i"
                :href="pick(st, ['url', 'Url', 'link', 'Link']) || buildStreamUrl(pick(st, ['platform', 'Platform']), pick(st, ['channel', 'Channel']))"
                target="_blank"
                rel="noopener"
                class="stream-row"
              >
                <span class="pulse-dot online"></span>
                <div style="min-width: 0; flex: 1">
                  <div class="st-title">{{ pick(st, ['displayName', 'DisplayName', 'title', 'Title', 'name', 'Name', 'channel', 'Channel'], 'Veyra Stream') }}</div>
                  <div class="st-plat">{{ pick(st, ['platform', 'Platform'], 'Live') }}</div>
                </div>
                <ExternalLink :size="13" class="text-gold" />
              </a>
            </div>
            <div v-else class="mini-empty">{{ t('veyra.home.noStreams') }}</div>
          </div>
        </div>

        <!-- Live Discord Community Widget -->
        <div class="panel-ornate discord-widget-panel">
          <div class="panel-header">
            <h3 class="panel-title"><MessageSquare :size="15" /> Discord</h3>
            <a :href="site.discordUrl" target="_blank" rel="noopener" class="panel-link">Join Server</a>
          </div>
          <div class="discord-widget-body">
            <iframe
              src="https://canary.discord.com/widget?id=1584523745710837902&theme=dark"
              width="350"
              height="500"
              allowtransparency="true"
              frameborder="0"
              sandbox="allow-popups allow-popups-to-escape-sandbox allow-same-origin allow-scripts"
              loading="lazy"
              class="discord-iframe"
              title="Veyra Online Discord"
            ></iframe>
          </div>
        </div>
      </aside>

      <!-- CENTER COLUMN -->
      <main class="portal-col center">
        <!-- Featured News -->
        <div class="panel-ornate">
          <div class="panel-header">
            <h3 class="panel-title"><Newspaper :size="15" /> {{ t('veyra.home.latestNews') }}</h3>
            <router-link to="/news" class="panel-link">{{ t('veyra.home.viewAll') }}</router-link>
          </div>
          <div class="panel-body">
            <div v-if="newsItems.length" class="news-cards">
              <router-link
                v-for="(n, idx) in newsItems.slice(0, 3)"
                :key="idx"
                to="/news"
                class="news-row"
                :class="{ featured: idx === 0 }"
              >
                <img
                  :src="pick(n, ['image', 'Image', 'thumbnail', 'Thumbnail', 'imageUrl', 'ImageUrl'], newsFallback(idx))"
                  alt="News"
                  class="news-thumb"
                  @error="(e) => onImgFallback(e, newsFallback(idx))"
                />
                <div class="news-meta">
                  <div class="news-top">
                    <span class="badge badge-gold" style="font-size: 9.5px">{{ pick(n, ['category', 'Category', 'type', 'Type'], 'Announcement') }}</span>
                    <span class="news-date">{{ formatDate(pick(n, ['publishedAtUtc', 'PublishedAtUtc', 'createdAt', 'CreatedAt', 'date', 'Date'])) }}</span>
                  </div>
                  <h4>{{ pick(n, ['title', 'Title'], 'Realm Update') }}</h4>
                  <p>{{ stripHtml(pick(n, ['summary', 'Summary', 'excerpt', 'Excerpt', 'content', 'Content'], '')) }}</p>
                </div>
              </router-link>
            </div>
            <div v-else class="news-cards">
              <router-link to="/features" class="news-row featured">
                <img src="/assets/veyra/veyra_loading_alexandria.png" alt="Veyra Beta" class="news-thumb" />
                <div class="news-meta">
                  <div class="news-top">
                    <span class="badge badge-gold" style="font-size: 9.5px">Open Beta</span>
                    <span class="news-date">Live Now</span>
                  </div>
                  <h4>Welcome to Veyra Online — Cap 130 Obsidian Edition</h4>
                  <p>Explore Alexandria, Baghdad, and Jupiter Temple with balanced CH/EU gameplay and UE 5.8 visuals.</p>
                </div>
              </router-link>
            </div>
          </div>
        </div>

        <!-- Live Unique Kills -->
        <div class="panel-ornate">
          <div class="panel-header">
            <h3 class="panel-title"><Skull :size="15" /> {{ t('veyra.home.liveUniqueKills') }}</h3>
            <span class="badge badge-crimson" style="font-size: 9.5px">{{ t('veyra.home.liveFeed') }}</span>
          </div>
          <div class="panel-body feed-scroll">
            <div v-if="uniqueKills.length" class="feed-list">
              <div v-for="(u, i) in uniqueKills.slice(0, 8)" :key="i" class="feed-row unique">
                <img
                  :src="getUniqueIcon(pick(u, ['uniqueCodeName', 'UniqueCodeName', 'codeName', 'CodeName', 'monsterCode', 'MonsterCode', 'targetName', 'TargetName', 'uniqueName', 'UniqueName']))"
                  alt="Unique"
                  class="feed-icon"
                  @error="(e) => onImgFallback(e, '/assets/images/uniques/MOB_RM_ROC.png')"
                />
                <div class="feed-text">
                  <router-link
                    :to="'/ranking/player/' + encodeURIComponent(pick(u, ['killerName', 'KillerName', 'killer', 'Killer', 'charName', 'CharName', 'playerName', 'PlayerName'], 'Unknown'))"
                    class="feed-actor text-gold"
                  >
                    {{ pick(u, ['killerName', 'KillerName', 'killer', 'Killer', 'charName', 'CharName', 'playerName', 'PlayerName'], 'Unknown') }}
                  </router-link>
                  <span class="feed-verb">slayed</span>
                  <strong class="feed-target">{{ pick(u, ['targetName', 'TargetName', 'uniqueName', 'UniqueName', 'monsterName', 'MonsterName', 'name', 'Name'], 'Unique Boss') }}</strong>
                </div>
                <span class="feed-time">{{ timeAgo(pick(u, ['atUtc', 'AtUtc', 'killedAt', 'KilledAt', 'time', 'Time', 'date', 'Date'])) }}</span>
              </div>
            </div>
            <div v-else class="mini-empty">{{ t('veyra.home.noUniqueKills') }}</div>
          </div>
        </div>

        <!-- Latest SOX Drops with Hover ItemTooltip -->
        <div class="panel-ornate">
          <div class="panel-header">
            <h3 class="panel-title"><Gem :size="15" /> {{ t('veyra.home.latestSoxDrops') }}</h3>
            <span class="badge badge-violet" style="font-size: 9.5px">{{ t('veyra.home.hoverStats') }}</span>
          </div>
          <div class="panel-body feed-scroll">
            <div v-if="soxDrops.length" class="feed-list">
              <div
                v-for="(s, i) in soxDrops.slice(0, 8)"
                :key="i"
                class="feed-row sox"
                @mouseenter="(e) => showTip(s, e)"
                @mousemove="moveTip"
                @mouseleave="hideTip"
                @click="pinItem = s"
              >
                <div class="sox-icon-frame">
                  <img :src="pick(s, ['itemIconUrl', 'ItemIconUrl', 'iconUrl', 'IconUrl', 'icon', 'Icon'], '/assets/images/slot.png')" alt="SOX" @error="(e) => onImgFallback(e)" />
                  <img src="/assets/images/seal.gif" class="seal-overlay" alt="Seal" />
                </div>
                <div class="feed-text">
                  <div class="sox-item-name">
                    {{ pick(s, ['itemName', 'ItemName', 'name', 'Name'], 'Mythic Seal Item') }}
                    <span v-if="Number(pick(s, ['plus', 'Plus', 'optLevel', 'OptLevel'], 0)) > 0" class="text-gold">+{{ pick(s, ['plus', 'Plus', 'optLevel', 'OptLevel']) }}</span>
                  </div>
                  <div class="sox-sub">
                    Obtained by
                    <router-link
                      :to="'/ranking/player/' + encodeURIComponent(pick(s, ['charName', 'CharName', 'playerName', 'PlayerName', 'owner', 'Owner'], 'Unknown'))"
                      class="text-gold"
                      @click.stop
                    >
                      {{ pick(s, ['charName', 'CharName', 'playerName', 'PlayerName', 'owner', 'Owner'], 'Unknown') }}
                    </router-link>
                  </div>
                </div>
                <span class="feed-time">{{ timeAgo(pick(s, ['atUtc', 'AtUtc', 'time', 'Time', 'createdAt', 'CreatedAt', 'date', 'Date'])) }}</span>
              </div>
            </div>
            <div v-else class="mini-empty">{{ t('veyra.home.noSoxDrops') }}</div>
          </div>
        </div>

        <!-- Live PvP & Job Kills -->
        <div class="panel-ornate">
          <div class="panel-header">
            <h3 class="panel-title"><Flame :size="15" /> {{ t('veyra.home.liveCombatFeed') }}</h3>
            <div class="mini-tabs">
              <button :class="{ active: combatTab === 'pvp' }" @click="combatTab = 'pvp'">PvP</button>
              <button :class="{ active: combatTab === 'job' }" @click="combatTab = 'job'">Job</button>
            </div>
          </div>
          <div class="panel-body feed-scroll">
            <div v-if="activeCombatFeed.length" class="feed-list">
              <div v-for="(k, i) in activeCombatFeed.slice(0, 8)" :key="i" class="feed-row pvp">
                <Swords :size="14" class="text-crimson" />
                <div class="feed-text">
                  <router-link
                    :to="'/ranking/player/' + encodeURIComponent(pick(k, ['killerName', 'KillerName', 'killer', 'Killer'], 'Unknown'))"
                    class="feed-actor text-gold"
                  >
                    {{ pick(k, ['killerName', 'KillerName', 'killer', 'Killer'], 'Unknown') }}
                  </router-link>
                  <span class="feed-verb">defeated</span>
                  <router-link
                    :to="'/ranking/player/' + encodeURIComponent(pick(k, ['killedName', 'KilledName', 'victim', 'Victim', 'victimName', 'VictimName', 'targetName', 'TargetName'], 'Unknown'))"
                    class="feed-target"
                  >
                    {{ pick(k, ['killedName', 'KilledName', 'victim', 'Victim', 'victimName', 'VictimName', 'targetName', 'TargetName'], 'Unknown') }}
                  </router-link>
                </div>
                <span class="feed-time">{{ timeAgo(pick(k, ['atUtc', 'AtUtc', 'time', 'Time', 'killedAt', 'KilledAt', 'date', 'Date'])) }}</span>
              </div>
            </div>
            <div v-else class="mini-empty">No recent {{ combatTab.toUpperCase() }} kills recorded.</div>
          </div>
        </div>
      </main>

      <!-- RIGHT COLUMN -->
      <aside class="portal-col">
        <!-- Server Time & Online Status -->
        <div class="panel-ornate">
          <div class="panel-header">
            <h3 class="panel-title"><Clock :size="15" /> {{ t('veyra.home.serverStatus') }}</h3>
            <span class="badge" :class="site.serverStatus.toLowerCase().includes('off') ? 'badge-crimson' : 'badge-online'">
              {{ site.serverStatus }}
            </span>
          </div>
          <div class="panel-body clock-box">
            <div class="server-clock tabular">{{ serverClockStr }}</div>
            <div class="server-date">{{ serverDateStr }}</div>
            <div class="cap-meter">
              <div class="cap-top">
                <span>{{ t('veyra.home.population') }}</span>
                <strong class="tabular text-gold">{{ formatNumber(site.onlinePlayers) }} / {{ formatNumber(site.maxPlayers) }}</strong>
              </div>
              <div class="cap-track">
                <div class="cap-fill" :style="{ width: Math.min(100, (site.onlinePlayers / Math.max(1, site.maxPlayers)) * 100) + '%' }"></div>
              </div>
            </div>
          </div>
        </div>

        <!-- Next Activities Countdowns -->
        <div class="panel-ornate">
          <div class="panel-header">
            <h3 class="panel-title"><CalendarClock :size="15" /> {{ t('veyra.home.nextActivities') }}</h3>
          </div>
          <div class="panel-body event-list">
            <div v-for="(ev, i) in upcomingEvents" :key="i" class="event-row">
              <div class="ev-info">
                <div class="ev-name">{{ ev.name }}</div>
                <div class="ev-sub">{{ ev.schedule }}</div>
              </div>
              <span class="ev-timer tabular">{{ ev.countdown }}</span>
            </div>
          </div>
        </div>

        <!-- Server Info & Rates -->
        <div class="panel-ornate">
          <div class="panel-header">
            <h3 class="panel-title"><ScrollText :size="15" /> {{ t('veyra.home.realmRates') }}</h3>
          </div>
          <div class="panel-body">
            <div class="rates-grid">
              <div class="rate-tile"><span>{{ t('veyra.home.levelCap') }}</span><strong>{{ site.cap }}</strong></div>
              <div class="rate-tile"><span>{{ t('veyra.home.mastery') }}</span><strong>{{ site.masteryCap }}</strong></div>
              <div class="rate-tile"><span>{{ t('veyra.home.races') }}</span><strong>{{ site.raceMode }}</strong></div>
              <div class="rate-tile"><span>{{ t('veyra.home.expSp') }}</span><strong>{{ site.rates.exp }}</strong></div>
              <div class="rate-tile"><span>{{ t('veyra.home.dropRate') }}</span><strong>{{ site.rates.drop }}</strong></div>
              <div class="rate-tile"><span>{{ t('veyra.home.goldRate') }}</span><strong>{{ site.rates.gold }}</strong></div>
              <div class="rate-tile"><span>{{ t('veyra.home.alchemy') }}</span><strong>{{ site.rates.alchemy }}</strong></div>
              <div class="rate-tile"><span>{{ t('veyra.home.degree') }}</span><strong>{{ site.maxDegree }}</strong></div>
            </div>
          </div>
        </div>

        <!-- Buy Silk CTA -->
        <div class="silk-cta panel-ornate">
          <div class="silk-glow"></div>
          <Coins :size="30" class="text-gold" />
          <h3 class="font-display text-gradient-gold" style="margin: 8px 0 4px; font-size: 18px">{{ t('veyra.home.imperialSilk') }}</h3>
          <p style="font-size: 12.5px; color: var(--text-secondary); margin: 0 0 14px">
            {{ t('veyra.home.silkDesc') }}
          </p>
          <router-link :to="auth.isAuthenticated ? '/dashboard?tab=donate' : '/login'" class="btn btn-gold" style="width: 100%">
            <Sparkles :size="15" /> {{ t('veyra.home.buySilk') }}
          </router-link>
        </div>
      </aside>
    </section>

    <ItemTooltip v-if="hoveredItem && !pinItem" :item="hoveredItem" :position="tipPos" />
    <ItemTooltip v-if="pinItem" :item="pinItem" :pinned="true" @close="pinItem = null" />
  </div>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import {
  CalendarClock,
  Castle,
  Clock,
  Coins,
  Crown,
  Download,
  ExternalLink,
  Flame,
  Gem,
  KeyRound,
  LayoutDashboard,
  MessageSquare,
  Newspaper,
  Radio,
  ScrollText,
  Shield,
  Skull,
  Smartphone,
  Sparkles,
  Swords,
  Trophy,
  UserPlus,
  Users
} from 'lucide-vue-next'
import ItemTooltip from '@/components/ItemTooltip.vue'
import { api } from '@/api/client'
import { useAuthStore } from '@/stores/auth'
import { useSiteStore } from '@/stores/site'
import {
  buildStreamUrl,
  extractArray,
  formatCountdown,
  formatDate,
  formatNumber,
  getGuildCrestUrl,
  getUniqueIcon,
  onImgFallback,
  pick,
  timeAgo
} from '@/utils/format'

const auth = useAuthStore()
const site = useSiteStore()
const router = useRouter()
const { t } = useI18n()

const heroSlides = [
  { img: '/assets/veyra/veyra_loading_alexandria.png', label: 'Alexandria' },
  { img: '/assets/veyra/veyra_loading_baghdad.png', label: 'Baghdad' },
  { img: '/assets/veyra/veyra_loading_phantom.png', label: 'Phantom Frontier' }
]
const heroIdx = ref(0)
let heroTimer: number | null = null

const newsItems = ref<any[]>([])
const uniqueKills = ref<any[]>([])
const soxDrops = ref<any[]>([])
const pvpKills = ref<any[]>([])
const jobKills = ref<any[]>([])
const streams = ref<any[]>([])
const events = ref<any[]>([])
const combatTab = ref<'pvp' | 'job'>('pvp')

// Quick login
const qlUser = ref('')
const qlPass = ref('')
const qlBusy = ref(false)

// Tooltip
const hoveredItem = ref<any>(null)
const pinItem = ref<any>(null)
const tipPos = ref({ x: 0, y: 0 })

function showTip(item: any, e: MouseEvent) {
  hoveredItem.value = item
  tipPos.value = { x: e.clientX, y: e.clientY }
}
function moveTip(e: MouseEvent) {
  tipPos.value = { x: e.clientX, y: e.clientY }
}
function hideTip() {
  hoveredItem.value = null
}

const activeCombatFeed = computed(() => (combatTab.value === 'pvp' ? pvpKills.value : jobKills.value))

const fortressRows = computed(() => {
  if (site.fortresses.length) {
    return site.fortresses.slice(0, 4).map((f: any) => ({
      name: pick(f, ['name', 'Name', 'fortressName', 'FortressName'], 'Fortress'),
      owner: pick(f, ['guildName', 'GuildName', 'owner', 'Owner', 'guild', 'Guild'], 'Unoccupied'),
      tax: `${pick(f, ['taxRatio', 'TaxRatio', 'tax', 'Tax'], 0)}% tax`,
      crest: pick(f, ['crest', 'Crest', 'guildCrest', 'GuildCrest'], '')
    }))
  }
  return [
    { name: 'Jangan Fortress', owner: 'Unoccupied', tax: '0% tax', crest: '' },
    { name: 'Hotan Fortress', owner: 'Unoccupied', tax: '0% tax', crest: '' },
    { name: 'Bandit Fortress', owner: 'Unoccupied', tax: '0% tax', crest: '' }
  ]
})

const serverClockStr = computed(() =>
  site.serverNow.toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit', second: '2-digit' })
)
const serverDateStr = computed(() =>
  site.serverNow.toLocaleDateString('en-US', { weekday: 'short', month: 'short', day: 'numeric', year: 'numeric' })
)

const upcomingEvents = computed(() => {
  if (events.value.length) {
    return events.value.slice(0, 5).map((e: any) => {
      const nextTime = pick(e, ['startUtc', 'StartUtc', 'nextAt', 'NextAt', 'nextRun', 'NextRun', 'startTime', 'StartTime'])
      const isActive = Boolean(pick(e, ['isActive', 'IsActive'], false))
      return {
        name: pick(e, ['name', 'Name', 'title', 'Title'], 'Realm Event'),
        schedule: pick(e, ['description', 'Description', 'schedule', 'Schedule', 'source', 'Source', 'day', 'Day', 'time', 'Time'], 'Daily'),
        countdown: isActive ? 'LIVE NOW' : nextTime
          ? formatCountdown(nextTime, site.nowMs)
          : pick(e, ['countdown', 'Countdown', 'remaining', 'Remaining'], 'Soon')
      }
    })
  }
  // Computed next-hour fallbacks so panel is always vibrant
  const now = new Date(site.nowMs)
  const nextFW = new Date(now)
  nextFW.setUTCHours(19, 0, 0, 0)
  const daysUntilSun = (7 - nextFW.getUTCDay()) % 7 || 7
  nextFW.setUTCDate(nextFW.getUTCDate() + daysUntilSun)
  const nextArena = new Date(now)
  nextArena.setUTCMinutes(0, 0, 0)
  nextArena.setUTCHours(nextArena.getUTCHours() + (2 - (nextArena.getUTCHours() % 2)))
  const nextMedusa = new Date(now)
  nextMedusa.setUTCHours(21, 0, 0, 0)
  if (nextMedusa <= now) nextMedusa.setUTCDate(nextMedusa.getUTCDate() + 1)
  return [
    { name: 'Battle Arena', schedule: 'Every 2 hours', countdown: formatCountdown(nextArena, site.nowMs) },
    { name: 'Medusa Spawn', schedule: 'Daily 21:00 UTC', countdown: formatCountdown(nextMedusa, site.nowMs) },
    { name: 'Fortress War', schedule: 'Sunday 19:00 UTC', countdown: formatCountdown(nextFW, site.nowMs) }
  ]
})

function newsFallback(idx: number) {
  const imgs = [
    '/assets/veyra/veyra_loading_alexandria.png',
    '/assets/veyra/veyra_loading_clash.png',
    '/assets/veyra/veyra_loading_jupiter.png'
  ]
  return imgs[idx % imgs.length]
}

function stripHtml(html: string) {
  return String(html || '').replace(/<[^>]+>/g, '').slice(0, 140)
}

async function quickLogin() {
  qlBusy.value = true
  try {
    await auth.login({ username: qlUser.value, password: qlPass.value })
    site.notify(`Welcome back, ${auth.username}!`, 'success')
    router.push('/dashboard')
  } catch (err: any) {
    site.notify(err.message || 'Login failed. Use the full Login page if CAPTCHA is required.', 'error')
  } finally {
    qlBusy.value = false
  }
}

async function quickLogout() {
  await auth.logout()
  site.notify('Signed out.', 'info')
}

const apkHref = ref('/mobile-update/android/latest.apk')

onMounted(async () => {
  heroTimer = window.setInterval(() => {
    if (document.hidden) return
    heroIdx.value = (heroIdx.value + 1) % heroSlides.length
  }, 6500)

  fetch('/mobile-update/android/version.json', { cache: 'no-store' })
    .then((r) => (r.ok ? r.json() : null))
    .then((data) => {
      if (data && data.versionCode) {
        apkHref.value = `/mobile-update/android/latest.apk?v=${encodeURIComponent(String(data.versionCode))}`
      }
    })
    .catch(() => {})

  const results = await Promise.allSettled([
    api.news({ limit: 3 }),
    api.uniqueHistory({ limit: 8 }),
    api.soxLog({ limit: 8 }),
    api.pvpLog({ limit: 8 }),
    api.jobLog({ limit: 8 }),
    api.streams(),
    api.eventSchedule()
  ])
  if (results[0].status === 'fulfilled') newsItems.value = extractArray(results[0].value)
  if (results[1].status === 'fulfilled') uniqueKills.value = extractArray(results[1].value)
  if (results[2].status === 'fulfilled') soxDrops.value = extractArray(results[2].value)
  if (results[3].status === 'fulfilled') pvpKills.value = extractArray(results[3].value)
  if (results[4].status === 'fulfilled') jobKills.value = extractArray(results[4].value)
  if (results[5].status === 'fulfilled') streams.value = extractArray(results[5].value)
  if (results[6].status === 'fulfilled') events.value = extractArray(results[6].value)
})

onBeforeUnmount(() => {
  if (heroTimer !== null) clearInterval(heroTimer)
})
</script>

<style scoped>
/* Hero */
.hero {
  position: relative;
  min-height: 620px;
  display: flex;
  align-items: center;
  overflow: hidden;
  border-bottom: 1px solid rgba(217, 164, 65, 0.25);
}
.hero-bg {
  position: absolute;
  inset: 0;
  background-size: cover;
  background-position: center;
  opacity: 0;
  transform: scale(1.06);
  transition: opacity 1.4s ease, transform 7s ease;
}
.hero-bg.active {
  opacity: 1;
  transform: scale(1);
}
.hero-vignette {
  position: absolute;
  inset: 0;
  background:
    radial-gradient(ellipse 80% 70% at 50% 42%, rgba(6, 8, 14, 0.42), rgba(6, 8, 14, 0.92)),
    linear-gradient(180deg, rgba(6, 8, 14, 0.65) 0%, rgba(6, 8, 14, 0.35) 40%, #06080e 100%);
}
.hero-content {
  position: relative;
  z-index: 3;
  text-align: center;
  padding: 72px 22px 54px;
  display: flex;
  flex-direction: column;
  align-items: center;
}
.beta-banner {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  padding: 6px 18px;
  border-radius: 999px;
  background: rgba(11, 15, 26, 0.8);
  border: 1px solid rgba(245, 212, 135, 0.52);
  color: var(--gold-200);
  font-family: var(--font-display);
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.16em;
  box-shadow: 0 0 24px rgba(217, 164, 65, 0.25);
  margin-bottom: 18px;
}
.hero-logo {
  width: min(560px, 88vw);
  height: auto;
  filter: drop-shadow(0 10px 24px rgba(0, 0, 0, 0.75));
  margin-bottom: 16px;
}
.hero-tagline {
  max-width: 680px;
  margin: 0 auto 28px;
  font-size: 15.5px;
  color: #e4dfcf;
  text-shadow: 0 2px 12px rgba(0, 0, 0, 0.9);
}
.hero-ctas {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 12px;
  margin-bottom: 16px;
}
.hero-tools {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 8px;
  margin-bottom: 22px;
}
.hero-tools a {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  padding: 5px 12px;
  border-radius: 999px;
  background: rgba(6, 8, 14, 0.68);
  border: 1px solid rgba(217, 164, 65, 0.28);
  color: var(--gold-200);
  font-size: 11.5px;
  font-weight: 600;
  transition: all 0.2s ease;
}
.hero-tools a:hover {
  border-color: var(--gold-200);
  background: rgba(217, 164, 65, 0.16);
  transform: translateY(-1px);
}
.hero-dots {
  display: flex;
  gap: 8px;
  margin-bottom: 28px;
}
.hero-dot {
  padding: 5px 12px;
  border-radius: 999px;
  background: rgba(6, 8, 14, 0.6);
  border: 1px solid rgba(255, 255, 255, 0.18);
  color: var(--text-secondary);
  font-size: 11px;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.2s ease;
}
.hero-dot.active {
  border-color: var(--gold-200);
  color: var(--gold-200);
  background: rgba(217, 164, 65, 0.16);
}

.telemetry-strip {
  display: flex;
  align-items: center;
  justify-content: center;
  flex-wrap: wrap;
  gap: 20px;
  padding: 16px 28px;
  border-radius: 12px;
  background: rgba(9, 13, 22, 0.94);
  border: 1px solid rgba(217, 164, 65, 0.34);
  box-shadow: 0 18px 42px rgba(0, 0, 0, 0.6);
}
.tel-item {
  display: flex;
  align-items: center;
  gap: 11px;
  text-align: left;
}
.tel-val {
  font-family: var(--font-display);
  font-size: 19px;
  font-weight: 800;
  color: #fff6dc;
  line-height: 1.1;
}
.tel-lbl {
  font-size: 11px;
  color: var(--text-muted);
  text-transform: uppercase;
  letter-spacing: 0.08em;
}
.tel-sep {
  width: 1px;
  height: 30px;
  background: rgba(217, 164, 65, 0.22);
}

/* 3-Column Portal Grid */
.portal-grid {
  display: grid;
  grid-template-columns: 310px 1fr 300px;
  gap: 20px;
  padding-top: 32px;
  padding-bottom: 40px;
  position: relative;
  z-index: 2;
}
.portal-col {
  display: flex;
  flex-direction: column;
  gap: 20px;
  min-width: 0;
}

.panel-link {
  font-size: 11.5px;
  color: var(--gold-200);
  font-weight: 600;
}
.panel-link:hover { text-decoration: underline; }

/* Fortress */
.fw-list { display: flex; flex-direction: column; gap: 10px; }
.fw-row {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 9px 10px;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.03);
  border: 1px solid rgba(255, 255, 255, 0.06);
}
.fw-crest {
  width: 34px;
  height: 34px;
  border-radius: 6px;
  background: rgba(0, 0, 0, 0.45);
  border: 1px solid rgba(217, 164, 65, 0.3);
  display: flex;
  align-items: center;
  justify-content: center;
  overflow: hidden;
  flex-shrink: 0;
}
.fw-crest img { width: 100%; height: 100%; object-fit: cover; }
.fw-info { flex: 1; min-width: 0; }
.fw-name { font-size: 12.5px; font-weight: 700; color: #f4f1ea; }
.fw-owner { font-size: 11.5px; color: var(--gold-200); }
.fw-owner.muted { color: var(--text-muted); }

/* Job Bar */
.job-bar-track {
  display: flex;
  height: 12px;
  border-radius: 99px;
  overflow: hidden;
  background: rgba(255, 255, 255, 0.06);
  margin-bottom: 14px;
}
.jb-hunter { background: linear-gradient(90deg, #1d4ed8, #60a5fa); }
.jb-trader { background: linear-gradient(90deg, #b07f28, #f5d487); }
.jb-thief { background: linear-gradient(90deg, #b91c1c, #f87171); }
.job-legend { display: flex; flex-direction: column; gap: 8px; }
.jl-item { display: flex; align-items: center; gap: 9px; font-size: 13px; }
.jl-item img { width: 22px; height: 22px; object-fit: contain; }
.jl-lbl { flex: 1; color: var(--text-secondary); }

/* Quick Login */
.ql-form { display: flex; flex-direction: column; gap: 9px; }
.ql-links { display: flex; justify-content: space-between; font-size: 12px; color: var(--gold-200); margin-top: 2px; }
.quick-user { text-align: center; padding: 8px 0; }
.qu-name { font-size: 18px; font-weight: 800; }

/* Streams */
.stream-list { display: flex; flex-direction: column; gap: 8px; }
.stream-row {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 9px 10px;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.03);
  border: 1px solid rgba(255, 255, 255, 0.06);
}
.stream-row:hover { border-color: var(--gold-400); }
.st-title { font-size: 13px; font-weight: 600; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.st-plat { font-size: 11px; color: var(--text-muted); }

/* Discord Widget */
.discord-widget-body {
  padding: 0;
  overflow: hidden;
  background: #1e2124;
}
.discord-iframe {
  display: block;
  width: 100%;
  height: 460px;
  border: 0;
}

/* News Cards */
.news-cards { display: flex; flex-direction: column; gap: 12px; }
.news-row {
  display: flex;
  gap: 14px;
  padding: 10px;
  border-radius: 9px;
  background: rgba(255, 255, 255, 0.025);
  border: 1px solid rgba(255, 255, 255, 0.06);
  transition: border-color 0.2s ease, transform 0.2s ease;
}
.news-row:hover { border-color: var(--gold-400); transform: translateY(-1px); }
.news-row.featured { flex-direction: column; gap: 12px; }
.news-thumb {
  width: 112px;
  height: 76px;
  border-radius: 7px;
  object-fit: cover;
  flex-shrink: 0;
}
.news-row.featured .news-thumb { width: 100%; height: 190px; }
.news-meta { min-width: 0; flex: 1; }
.news-top { display: flex; justify-content: space-between; align-items: center; gap: 8px; margin-bottom: 5px; }
.news-date { font-size: 11px; color: var(--text-muted); }
.news-meta h4 { margin: 0 0 4px; font-family: var(--font-display); font-size: 14.5px; color: #fff6dc; }
.news-meta p { margin: 0; font-size: 12.5px; color: var(--text-secondary); display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden; }

/* Feeds */
.feed-scroll { max-height: 310px; overflow-y: auto; }
.feed-list { display: flex; flex-direction: column; gap: 8px; }
.feed-row {
  display: flex;
  align-items: center;
  gap: 11px;
  padding: 9px 11px;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.025);
  border: 1px solid rgba(255, 255, 255, 0.05);
  border-left: 3px solid transparent;
}
.feed-row.unique { border-left-color: #ef4444; }
.feed-row.sox { border-left-color: #c77dff; cursor: pointer; }
.feed-row.sox:hover { border-color: rgba(199, 125, 255, 0.5); background: rgba(199, 125, 255, 0.06); }
.feed-row.pvp { border-left-color: #4cc9f0; }

.feed-icon { width: 34px; height: 34px; border-radius: 6px; object-fit: cover; flex-shrink: 0; }
.sox-icon-frame {
  position: relative;
  width: 36px;
  height: 36px;
  border-radius: 6px;
  background: #060910;
  border: 1px solid rgba(199, 125, 255, 0.45);
  overflow: hidden;
  flex-shrink: 0;
  display: flex;
  align-items: center;
  justify-content: center;
}
.sox-icon-frame img { width: 32px; height: 32px; object-fit: contain; }
.sox-icon-frame .seal-overlay { position: absolute; inset: 0; width: 100%; height: 100%; mix-blend-mode: screen; opacity: 0.85; }
.feed-text { flex: 1; min-width: 0; font-size: 13px; }
.feed-actor { font-weight: 700; }
.feed-verb { color: var(--text-muted); margin: 0 5px; }
.feed-target { color: #f4f1ea; }
.sox-item-name { font-weight: 700; color: #e2b8ff; font-size: 13px; }
.sox-sub { font-size: 11.5px; color: var(--text-muted); }
.feed-time { font-size: 11px; color: var(--text-muted); white-space: nowrap; }
.text-crimson { color: #f87171; flex-shrink: 0; }

.mini-tabs { display: flex; gap: 4px; }
.mini-tabs button {
  padding: 3px 9px;
  border-radius: 4px;
  border: 1px solid rgba(255,255,255,0.12);
  background: transparent;
  color: var(--text-muted);
  font-size: 10.5px;
  font-weight: 700;
  cursor: pointer;
}
.mini-tabs button.active {
  background: rgba(217, 164, 65, 0.2);
  border-color: var(--gold-400);
  color: var(--gold-200);
}

/* Server Clock */
.clock-box { text-align: center; }
.server-clock {
  font-family: var(--font-display);
  font-size: 30px;
  font-weight: 800;
  color: var(--gold-200);
  letter-spacing: 0.08em;
}
.server-date { font-size: 12px; color: var(--text-muted); margin-bottom: 14px; }
.cap-top { display: flex; justify-content: space-between; font-size: 12px; margin-bottom: 6px; color: var(--text-secondary); }
.cap-track { height: 8px; border-radius: 99px; background: rgba(255,255,255,0.08); overflow: hidden; }
.cap-fill { height: 100%; background: linear-gradient(90deg, #10b981, #4cc9f0); border-radius: 99px; }

/* Events */
.event-list { display: flex; flex-direction: column; gap: 10px; }
.event-row {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 8px;
  padding: 9px 11px;
  border-radius: 8px;
  background: rgba(255,255,255,0.03);
  border: 1px solid rgba(255,255,255,0.06);
}
.ev-name { font-size: 13px; font-weight: 700; }
.ev-sub { font-size: 11px; color: var(--text-muted); }
.ev-timer {
  font-size: 12px;
  font-weight: 700;
  color: var(--arcane-cyan);
  background: rgba(76, 201, 240, 0.12);
  padding: 3px 8px;
  border-radius: 5px;
}

/* Rates */
.rates-grid {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 8px;
}
.rate-tile {
  padding: 9px 10px;
  border-radius: 7px;
  background: rgba(255, 255, 255, 0.03);
  border: 1px solid rgba(255, 255, 255, 0.06);
  display: flex;
  flex-direction: column;
}
.rate-tile span { font-size: 10.5px; color: var(--text-muted); text-transform: uppercase; letter-spacing: 0.06em; }
.rate-tile strong { font-size: 13.5px; color: var(--gold-200); margin-top: 2px; }

/* Buy Silk CTA */
.silk-cta {
  padding: 24px 18px;
  text-align: center;
  position: relative;
  overflow: hidden;
  border-color: rgba(217, 164, 65, 0.44);
}
.silk-glow {
  position: absolute;
  top: -30px;
  left: 50%;
  transform: translateX(-50%);
  width: 180px;
  height: 120px;
  background: radial-gradient(circle, rgba(217, 164, 65, 0.25), transparent 70%);
  pointer-events: none;
}

.mini-empty {
  text-align: center;
  padding: 22px 10px;
  font-size: 13px;
  color: var(--text-muted);
}

@media (max-width: 1180px) {
  .portal-grid { grid-template-columns: 1fr 1fr; }
  .portal-col.center { grid-column: 1 / -1; order: -1; }
}
@media (max-width: 720px) {
  .portal-grid { grid-template-columns: 1fr; }
  .tel-sep { display: none; }
  .hero { min-height: 540px; }
}
</style>
