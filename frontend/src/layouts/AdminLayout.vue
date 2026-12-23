<template>
  <div class="admin-shell">
    <aside class="admin-sidebar" :class="{ open: sidebarOpen }">
      <div class="as-brand">
        <router-link to="/" class="as-logo-link">
          <img src="/assets/veyra/veyra_icon_emblem.jpg" alt="Veyra" />
          <div>
            <div class="font-display text-gold" style="font-size: 14px; font-weight: 800">VEYRA GM</div>
            <div style="font-size: 11px; color: var(--text-muted)">Control Center</div>
          </div>
        </router-link>
      </div>

      <nav class="as-nav">
        <div class="as-group">Overview</div>
        <router-link to="/admin/dashboard" active-class="active" @click="sidebarOpen = false">
          <LayoutDashboard :size="16" /> Dashboard
        </router-link>
        <div class="as-group">Game Management</div>
        <router-link to="/admin/game-features/players" active-class="active" @click="sidebarOpen = false">
          <Users :size="16" /> Player Inspector
        </router-link>
        <router-link to="/admin/ranking-tabs" active-class="active" @click="sidebarOpen = false">
          <Trophy :size="16" /> Ranking Tabs
        </router-link>
        <div class="as-group">Portal Content</div>
        <router-link to="/admin/news" active-class="active" @click="sidebarOpen = false">
          <Newspaper :size="16" /> News & Updates
        </router-link>
        <router-link to="/admin/downloads" active-class="active" @click="sidebarOpen = false">
          <Download :size="16" /> Downloads
        </router-link>
        <router-link to="/admin/pages" active-class="active" @click="sidebarOpen = false">
          <FileText :size="16" /> CMS Pages
        </router-link>
        <router-link to="/admin/streams" active-class="active" @click="sidebarOpen = false">
          <Radio :size="16" /> Streams
        </router-link>
        <div class="as-group">Monetization & System</div>
        <router-link to="/admin/donations" active-class="active" @click="sidebarOpen = false">
          <CreditCard :size="16" /> Donations
        </router-link>
        <router-link to="/admin/settings" active-class="active" @click="sidebarOpen = false">
          <Settings :size="16" /> Site Settings
        </router-link>
      </nav>

      <div class="as-footer">
        <router-link to="/" class="btn btn-obsidian btn-sm" style="width: 100%">
          <ArrowLeft :size="14" /> Back to Site
        </router-link>
        <button class="btn btn-danger btn-sm" style="width: 100%" @click="logout">
          <LogOut :size="14" /> Sign Out
        </button>
      </div>
    </aside>

    <div class="admin-main">
      <header class="admin-topbar">
        <button class="mobile-menu-btn" @click="sidebarOpen = !sidebarOpen">
          <Menu :size="20" />
        </button>
        <div class="at-title font-display">Veyra Online • Administration</div>
        <div class="at-user">
          <span class="badge badge-gold"><Shield :size="12" /> {{ auth.username || 'GM' }}</span>
        </div>
      </header>
      <div class="admin-content">
        <router-view />
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import {
  ArrowLeft,
  CreditCard,
  Download,
  FileText,
  LayoutDashboard,
  LogOut,
  Menu,
  Newspaper,
  Radio,
  Settings,
  Shield,
  Trophy,
  Users
} from 'lucide-vue-next'
import { useAuthStore } from '@/stores/auth'

const auth = useAuthStore()
const router = useRouter()
const sidebarOpen = ref(false)

async function logout() {
  await auth.logout()
  router.push('/login')
}
</script>

<style scoped>
.admin-shell {
  min-height: 100vh;
  display: flex;
  background: var(--bg-void);
}
.admin-sidebar {
  width: 260px;
  flex-shrink: 0;
  background: linear-gradient(180deg, #0d1220, #070a12);
  border-right: 1px solid rgba(217, 164, 65, 0.2);
  display: flex;
  flex-direction: column;
  position: sticky;
  top: 0;
  height: 100vh;
  z-index: 50;
}
.as-brand {
  padding: 18px 20px;
  border-bottom: 1px solid rgba(255, 255, 255, 0.06);
}
.as-logo-link {
  display: flex;
  align-items: center;
  gap: 11px;
}
.as-logo-link img {
  width: 38px;
  height: 38px;
  border-radius: 8px;
  border: 1px solid var(--border-gold);
}
.as-nav {
  flex: 1;
  overflow-y: auto;
  padding: 14px 12px;
  display: flex;
  flex-direction: column;
  gap: 4px;
}
.as-group {
  font-size: 10px;
  letter-spacing: 0.16em;
  text-transform: uppercase;
  color: var(--text-muted);
  padding: 12px 10px 4px;
  font-weight: 700;
}
.as-nav a {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 10px 12px;
  border-radius: 8px;
  color: var(--text-secondary);
  font-size: 13.5px;
  font-weight: 500;
  transition: all 0.18s ease;
}
.as-nav a:hover {
  background: rgba(217, 164, 65, 0.09);
  color: var(--gold-200);
}
.as-nav a.active {
  background: linear-gradient(90deg, rgba(217, 164, 65, 0.22), rgba(217, 164, 65, 0.05));
  color: var(--gold-200);
  border-left: 3px solid var(--gold-200);
}
.as-footer {
  padding: 14px;
  border-top: 1px solid rgba(255, 255, 255, 0.06);
  display: flex;
  flex-direction: column;
  gap: 8px;
}
.admin-main {
  flex: 1;
  min-width: 0;
  display: flex;
  flex-direction: column;
}
.admin-topbar {
  height: 64px;
  padding: 0 24px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  background: rgba(11, 15, 26, 0.96);
  border-bottom: 1px solid rgba(217, 164, 65, 0.16);
  position: sticky;
  top: 0;
  z-index: 40;
}
.at-title {
  font-size: 13px;
  letter-spacing: 0.12em;
  color: var(--gold-200);
}
.admin-content {
  padding: 26px;
  flex: 1;
}
.mobile-menu-btn {
  display: none;
  background: transparent;
  border: 1px solid rgba(217, 164, 65, 0.3);
  color: var(--gold-200);
  padding: 6px;
  border-radius: 6px;
  cursor: pointer;
}
@media (max-width: 960px) {
  .admin-sidebar {
    position: fixed;
    left: -270px;
    transition: left 0.25s ease;
  }
  .admin-sidebar.open { left: 0; }
  .mobile-menu-btn { display: inline-flex; }
  .admin-content { padding: 16px; }
}
</style>
