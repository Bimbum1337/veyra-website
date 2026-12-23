<template>
  <header class="navbar" :class="{ scrolled }">
    <div class="container nav-inner">
      <!-- Brand -->
      <router-link to="/" class="brand" @click="mobileOpen = false">
        <img src="/assets/veyra/veyra_icon_emblem.jpg" alt="Veyra" class="brand-emblem" />
        <img src="/assets/veyra/veyra_logo_text_512w.png" alt="Veyra Online" class="brand-wordmark" />
      </router-link>

      <!-- Desktop Nav -->
      <nav class="nav-links">
        <router-link to="/" class="nav-link" exact-active-class="active">{{ t('veyra.nav.home') }}</router-link>
        <router-link to="/ranking" class="nav-link" active-class="active">{{ t('veyra.nav.ranking') }}</router-link>
        <router-link to="/drop-tracker" class="nav-link" active-class="active">{{ t('veyra.nav.drops') }}</router-link>
        <router-link to="/download" class="nav-link" active-class="active">{{ t('veyra.nav.download') }}</router-link>
        <router-link to="/news" class="nav-link" active-class="active">{{ t('veyra.nav.news') }}</router-link>

        <!-- Tools Dropdown -->
        <div class="nav-dropdown" @mouseenter="toolsOpen = true" @mouseleave="toolsOpen = false">
          <button class="nav-link dropdown-trigger" type="button" @click="toolsOpen = !toolsOpen">
            {{ t('veyra.nav.tools') }} <ChevronDown :size="14" />
          </button>
          <Transition name="fade">
            <div v-show="toolsOpen" class="dropdown-menu">
              <router-link to="/uniques" class="dd-item" @click="toolsOpen = false">
                <Skull :size="14" /> {{ t('veyra.nav.uniques') }}
              </router-link>
              <router-link to="/alchemy" class="dd-item" @click="toolsOpen = false">
                <Flame :size="14" /> {{ t('veyra.nav.alchemy') }}
              </router-link>
              <router-link to="/compare" class="dd-item" @click="toolsOpen = false">
                <Swords :size="14" /> {{ t('veyra.nav.compare') }}
              </router-link>
              <router-link to="/build-planner" class="dd-item" @click="toolsOpen = false">
                <Compass :size="14" /> {{ t('veyra.nav.buildPlanner') }}
              </router-link>
              <router-link to="/drop-tracker" class="dd-item" @click="toolsOpen = false">
                <Crosshair :size="14" /> {{ t('veyra.nav.dropTracker') }}
              </router-link>
            </div>
          </Transition>
        </div>

        <!-- Info Dropdown -->
        <div class="nav-dropdown" @mouseenter="infoOpen = true" @mouseleave="infoOpen = false">
          <button class="nav-link dropdown-trigger" type="button" @click="infoOpen = !infoOpen">
            {{ t('veyra.nav.info') }} <ChevronDown :size="14" />
          </button>
          <Transition name="fade">
            <div v-show="infoOpen" class="dropdown-menu">
              <router-link to="/features" class="dd-item" @click="infoOpen = false">
                <Sparkles :size="14" /> {{ t('veyra.nav.features') }}
              </router-link>
              <router-link to="/teaser" class="dd-item" @click="infoOpen = false">
                <Timer :size="14" /> {{ t('veyra.nav.teaser') }}
              </router-link>
              <div v-if="site.pages.length" class="dd-divider"></div>
              <router-link
                v-for="p in site.pages"
                :key="p.slug"
                :to="'/p/' + p.slug"
                class="dd-item"
                @click="infoOpen = false"
              >
                <FileText :size="14" /> {{ p.title }}
              </router-link>
            </div>
          </Transition>
        </div>
      </nav>

      <!-- Right Actions -->
      <div class="nav-actions">
        <!-- Global Ctrl+K Command Palette Trigger -->
        <button class="cmd-trigger hide-sm" type="button" @click="openPalette" title="Quick Search (Ctrl+K)">
          <Search :size="13" />
          <span>{{ t('veyra.nav.search') }}</span>
          <kbd>Ctrl K</kbd>
        </button>

        <!-- Language Switcher -->
        <div class="lang-wrap" @mouseenter="langOpen = true" @mouseleave="langOpen = false">
          <button class="lang-btn" type="button" @click="langOpen = !langOpen">
            <Globe :size="14" /> {{ currentLocale.toUpperCase() }}
          </button>
          <Transition name="fade">
            <div v-show="langOpen" class="dropdown-menu lang-menu">
              <button
                v-for="loc in SUPPORTED_LOCALES"
                :key="loc.code"
                class="dd-item"
                :class="{ active: currentLocale === loc.code }"
                @click="pickLocale(loc.code)"
              >
                <span>{{ loc.label }}</span>
                <span class="loc-name">{{ loc.name }}</span>
              </button>
            </div>
          </Transition>
        </div>

        <template v-if="auth.isAuthenticated">
          <div class="nav-dropdown" @mouseenter="userOpen = true" @mouseleave="userOpen = false">
            <button class="btn btn-obsidian btn-sm" type="button" @click="userOpen = !userOpen">
              <User :size="14" /> {{ auth.username || 'Account' }} <ChevronDown :size="13" />
            </button>
            <Transition name="fade">
              <div v-show="userOpen" class="dropdown-menu right">
                <router-link to="/dashboard" class="dd-item" @click="userOpen = false">
                  <LayoutDashboard :size="14" /> {{ t('veyra.nav.dashboard') }}
                </router-link>
                <router-link v-if="auth.isReseller" to="/reseller/dashboard" class="dd-item" @click="userOpen = false">
                  <Coins :size="14" /> {{ t('veyra.nav.resellerPanel') }}
                </router-link>
                <router-link v-if="auth.isAdmin" to="/admin/dashboard" class="dd-item" @click="userOpen = false">
                  <Shield :size="14" /> {{ t('veyra.nav.adminPanel') }}
                </router-link>
                <div class="dd-divider"></div>
                <button class="dd-item danger" @click="handleLogout">
                  <LogOut :size="14" /> {{ t('veyra.nav.signOut') }}
                </button>
              </div>
            </Transition>
          </div>
        </template>
        <template v-else>
          <router-link to="/login" class="btn btn-obsidian btn-sm hide-sm">{{ t('veyra.nav.login') }}</router-link>
          <router-link to="/register" class="btn btn-gold btn-sm hide-sm">{{ t('veyra.nav.playFree') }}</router-link>
        </template>

        <button class="mobile-toggle" @click="mobileOpen = !mobileOpen" aria-label="Menu">
          <X v-if="mobileOpen" :size="22" />
          <Menu v-else :size="22" />
        </button>
      </div>
    </div>

    <!-- Mobile Drawer -->
    <Transition name="slide-up">
      <div v-if="mobileOpen" class="mobile-drawer">
        <div class="mobile-links">
          <router-link to="/" @click="mobileOpen = false">{{ t('veyra.nav.home') }}</router-link>
          <router-link to="/ranking" @click="mobileOpen = false">{{ t('veyra.nav.ranking') }}</router-link>
          <router-link to="/drop-tracker" @click="mobileOpen = false">{{ t('veyra.nav.dropTracker') }}</router-link>
          <router-link to="/uniques" @click="mobileOpen = false">{{ t('veyra.nav.uniques') }}</router-link>
          <router-link to="/alchemy" @click="mobileOpen = false">{{ t('veyra.nav.alchemy') }}</router-link>
          <router-link to="/compare" @click="mobileOpen = false">{{ t('veyra.nav.compare') }}</router-link>
          <router-link to="/build-planner" @click="mobileOpen = false">{{ t('veyra.nav.buildPlanner') }}</router-link>
          <router-link to="/download" @click="mobileOpen = false">{{ t('veyra.nav.download') }}</router-link>
          <router-link to="/news" @click="mobileOpen = false">{{ t('veyra.nav.news') }}</router-link>
          <router-link to="/features" @click="mobileOpen = false">{{ t('veyra.nav.features') }}</router-link>
          <router-link v-for="p in site.pages" :key="p.slug" :to="'/p/' + p.slug" @click="mobileOpen = false">
            {{ p.title }}
          </router-link>
        </div>
        <div class="mobile-auth">
          <template v-if="auth.isAuthenticated">
            <router-link to="/dashboard" class="btn btn-gold" @click="mobileOpen = false">{{ t('veyra.nav.dashboard') }}</router-link>
            <router-link v-if="auth.isAdmin" to="/admin/dashboard" class="btn btn-obsidian" @click="mobileOpen = false">{{ t('veyra.nav.adminPanel') }}</router-link>
            <button class="btn btn-danger" @click="handleLogout">{{ t('veyra.nav.signOut') }}</button>
          </template>
          <template v-else>
            <router-link to="/login" class="btn btn-obsidian" @click="mobileOpen = false">{{ t('veyra.nav.login') }}</router-link>
            <router-link to="/register" class="btn btn-gold" @click="mobileOpen = false">{{ t('veyra.nav.register') }}</router-link>
          </template>
        </div>
      </div>
    </Transition>
  </header>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import {
  ChevronDown,
  Coins,
  Compass,
  Crosshair,
  FileText,
  Flame,
  Globe,
  LayoutDashboard,
  LogOut,
  Menu,
  Search,
  Shield,
  Skull,
  Sparkles,
  Swords,
  Timer,
  User,
  X
} from 'lucide-vue-next'
import { useAuthStore } from '@/stores/auth'
import { useSiteStore } from '@/stores/site'
import { setAppLocale, SUPPORTED_LOCALES } from '@/i18n'

const auth = useAuthStore()
const site = useSiteStore()
const router = useRouter()
const { locale, t } = useI18n()

const scrolled = ref(false)
const toolsOpen = ref(false)
const infoOpen = ref(false)
const langOpen = ref(false)
const userOpen = ref(false)
const mobileOpen = ref(false)
const currentLocale = computed(() => String(locale.value || 'en'))

function openPalette() {
  window.dispatchEvent(new CustomEvent('veyra:open-palette'))
}

function onScroll() {
  scrolled.value = window.scrollY > 24
}

async function pickLocale(code: string) {
  await setAppLocale(code)
  langOpen.value = false
}

async function handleLogout() {
  userOpen.value = false
  mobileOpen.value = false
  await auth.logout()
  site.notify('Signed out of Veyra Online.', 'info')
  router.push('/')
}

onMounted(() => window.addEventListener('scroll', onScroll, { passive: true }))
onBeforeUnmount(() => window.removeEventListener('scroll', onScroll))
</script>

<style scoped>
.navbar {
  position: sticky;
  top: 0;
  z-index: 1000;
  height: var(--nav-height);
  background: rgba(8, 11, 20, 0.96);
  border-bottom: 1px solid rgba(217, 164, 65, 0.16);
  transition: background 0.25s ease, border-color 0.25s ease, box-shadow 0.25s ease;
}
.navbar.scrolled {
  background: rgba(6, 8, 14, 0.94);
  border-bottom-color: rgba(217, 164, 65, 0.34);
  box-shadow: 0 12px 34px rgba(0, 0, 0, 0.55);
}
.nav-inner {
  height: 100%;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 18px;
}
.brand {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  flex-shrink: 0;
}
.brand-emblem {
  width: 38px;
  height: 38px;
  border-radius: 8px;
  object-fit: cover;
  border: 1px solid rgba(217, 164, 65, 0.5);
  box-shadow: 0 0 14px rgba(217, 164, 65, 0.24);
}
.brand-wordmark {
  height: 30px;
  width: auto;
  object-fit: contain;
}

.nav-links {
  display: flex;
  align-items: center;
  gap: 4px;
}
.nav-link {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  padding: 8px 11px;
  border-radius: 6px;
  font-family: var(--font-display);
  font-size: 11.5px;
  font-weight: 700;
  letter-spacing: 0.09em;
  text-transform: uppercase;
  color: var(--text-secondary);
  background: transparent;
  border: 0;
  cursor: pointer;
  transition: color 0.2s ease, background 0.2s ease;
  position: relative;
}
.nav-link:hover,
.nav-link.active {
  color: var(--gold-200);
  background: rgba(217, 164, 65, 0.09);
}
.nav-link.active::after {
  content: '';
  position: absolute;
  left: 12px;
  right: 12px;
  bottom: 2px;
  height: 2px;
  border-radius: 99px;
  background: linear-gradient(90deg, transparent, var(--gold-200), transparent);
}

.nav-dropdown,
.lang-wrap {
  position: relative;
}
.dropdown-menu {
  position: absolute;
  top: calc(100% + 6px);
  left: 0;
  min-width: 210px;
  padding: 7px;
  border-radius: 10px;
  background: rgba(10, 14, 24, 0.98);
  border: 1px solid var(--border-gold);
  box-shadow: 0 22px 50px rgba(0, 0, 0, 0.72);
  z-index: 1200;
}
.dropdown-menu.right {
  left: auto;
  right: 0;
}
.lang-menu {
  left: auto;
  right: 0;
  min-width: 150px;
  max-height: 300px;
  overflow-y: auto;
}
.dd-item {
  display: flex;
  align-items: center;
  gap: 9px;
  width: 100%;
  text-align: left;
  padding: 9px 11px;
  border-radius: 6px;
  border: 0;
  background: transparent;
  color: var(--text-secondary);
  font-size: 13px;
  font-weight: 500;
  cursor: pointer;
  transition: background 0.16s ease, color 0.16s ease;
}
.dd-item:hover,
.dd-item.active {
  background: rgba(217, 164, 65, 0.14);
  color: var(--gold-200);
}
.dd-item.danger:hover {
  background: rgba(239, 68, 68, 0.16);
  color: #fca5a5;
}
.dd-divider {
  height: 1px;
  background: rgba(255, 255, 255, 0.08);
  margin: 5px 6px;
}
.loc-name {
  margin-left: auto;
  font-size: 11px;
  color: var(--text-muted);
}

.nav-actions {
  display: flex;
  align-items: center;
  gap: 8px;
}
.lang-btn {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  padding: 7px 10px;
  border-radius: 6px;
  background: rgba(255, 255, 255, 0.04);
  border: 1px solid rgba(255, 255, 255, 0.1);
  color: var(--text-secondary);
  font-size: 11.5px;
  font-weight: 700;
  cursor: pointer;
}
.lang-btn:hover { border-color: var(--gold-400); color: var(--gold-200); }

.cmd-trigger {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 6px 10px;
  border-radius: 7px;
  background: rgba(255, 255, 255, 0.045);
  border: 1px solid rgba(217, 164, 65, 0.25);
  color: var(--text-secondary);
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
  transition: border-color 0.2s ease, color 0.2s ease;
}
.cmd-trigger:hover { border-color: var(--gold-200); color: var(--gold-200); }
.cmd-trigger kbd {
  font-size: 10px;
  padding: 1px 5px;
  border-radius: 4px;
  background: rgba(0, 0, 0, 0.35);
  color: var(--text-muted);
  border: 1px solid rgba(255, 255, 255, 0.1);
}

.mobile-toggle {
  display: none;
  background: rgba(255, 255, 255, 0.05);
  border: 1px solid rgba(217, 164, 65, 0.25);
  border-radius: 6px;
  padding: 7px;
  color: var(--gold-200);
  cursor: pointer;
}

.mobile-drawer {
  position: absolute;
  top: var(--nav-height);
  left: 0;
  right: 0;
  background: rgba(6, 9, 16, 0.98);
  border-bottom: 1px solid var(--border-gold);
  padding: 18px 20px 26px;
  box-shadow: 0 26px 60px rgba(0, 0, 0, 0.85);
}
.mobile-links {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 8px;
  margin-bottom: 16px;
}
.mobile-links a {
  padding: 10px 12px;
  border-radius: 7px;
  background: rgba(255, 255, 255, 0.04);
  border: 1px solid rgba(255, 255, 255, 0.06);
  font-family: var(--font-display);
  font-size: 12px;
  letter-spacing: 0.08em;
  text-transform: uppercase;
}
.mobile-auth {
  display: flex;
  gap: 10px;
  flex-wrap: wrap;
}
.mobile-auth > * { flex: 1; }

@media (max-width: 1180px) {
  .nav-links { display: none; }
  .mobile-toggle { display: inline-flex; }
}
@media (max-width: 640px) {
  .hide-sm { display: none; }
  .brand-wordmark { height: 24px; }
}
</style>
