<template>
  <div class="reseller-shell">
    <header class="rs-header">
      <div class="container rs-inner">
        <router-link to="/" class="rs-brand">
          <img src="/assets/veyra/veyra_icon_emblem.jpg" alt="Veyra" />
          <span class="font-display text-gold">VEYRA RESELLER</span>
        </router-link>
        <div class="rs-actions">
          <span class="badge badge-gold"><Coins :size="12" /> {{ auth.username }}</span>
          <router-link to="/" class="btn btn-obsidian btn-sm">Portal</router-link>
          <button class="btn btn-danger btn-sm" @click="logout">Sign Out</button>
        </div>
      </div>
    </header>
    <main class="container" style="padding: 36px 22px 80px">
      <router-view />
    </main>
  </div>
</template>

<script setup lang="ts">
import { useRouter } from 'vue-router'
import { Coins } from 'lucide-vue-next'
import { useAuthStore } from '@/stores/auth'

const auth = useAuthStore()
const router = useRouter()

async function logout() {
  await auth.logout()
  router.push('/login')
}
</script>

<style scoped>
.reseller-shell { min-height: 100vh; }
.rs-header {
  height: 70px;
  background: rgba(8, 11, 20, 0.96);
  border-bottom: 1px solid rgba(217, 164, 65, 0.25);
  position: sticky;
  top: 0;
  z-index: 40;
}
.rs-inner {
  height: 100%;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}
.rs-brand { display: flex; align-items: center; gap: 10px; font-weight: 800; letter-spacing: 0.1em; }
.rs-brand img { width: 34px; height: 34px; border-radius: 7px; border: 1px solid var(--border-gold); }
.rs-actions { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; }
</style>
