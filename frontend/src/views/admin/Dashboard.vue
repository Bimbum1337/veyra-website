<template>
  <div>
    <h1 class="font-display text-gradient-gold" style="margin: 0 0 22px">GM Overview</h1>

    <div class="kpi-grid">
      <div class="panel-ornate kpi-card">
        <Users :size="22" class="text-gold" />
        <div class="kpi-val tabular">{{ formatNumber(stats.online) }}</div>
        <div class="kpi-lbl">Online Players</div>
      </div>
      <div class="panel-ornate kpi-card">
        <Shield :size="22" class="text-gold" />
        <div class="kpi-val tabular">{{ formatNumber(stats.accounts) }}</div>
        <div class="kpi-lbl">Total Accounts</div>
      </div>
      <div class="panel-ornate kpi-card">
        <Coins :size="22" class="text-gold" />
        <div class="kpi-val tabular">${{ formatNumber(stats.revenue) }}</div>
        <div class="kpi-lbl">Total Revenue</div>
      </div>
      <div class="panel-ornate kpi-card">
        <Activity :size="22" class="text-gold" />
        <div class="kpi-val tabular">{{ formatNumber(stats.donations) }}</div>
        <div class="kpi-lbl">Donation Orders</div>
      </div>
    </div>

    <div class="quick-grid" style="margin-top: 24px">
      <router-link to="/admin/game-features/players" class="panel-ornate q-tile">
        <Users :size="24" class="text-gold" />
        <strong class="font-display">Player Inspector</strong>
        <span>Inspect gear, bag, storage, pets &amp; logs</span>
      </router-link>
      <router-link to="/admin/news" class="panel-ornate q-tile">
        <Newspaper :size="24" class="text-gold" />
        <strong class="font-display">News Manager</strong>
        <span>Publish announcements &amp; patch notes</span>
      </router-link>
      <router-link to="/admin/downloads" class="panel-ornate q-tile">
        <Download :size="24" class="text-gold" />
        <strong class="font-display">Downloads</strong>
        <span>Manage client mirrors &amp; versions</span>
      </router-link>
      <router-link to="/admin/settings" class="panel-ornate q-tile">
        <Settings :size="24" class="text-gold" />
        <strong class="font-display">Site Settings</strong>
        <span>Configure rates, Discord &amp; server cap</span>
      </router-link>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted, reactive } from 'vue'
import { Activity, Coins, Download, Newspaper, Settings, Shield, Users } from 'lucide-vue-next'
import { api } from '@/api/client'
import { formatNumber, pick } from '@/utils/format'

const stats = reactive({ online: 0, accounts: 0, revenue: 0, donations: 0 })

onMounted(async () => {
  const [h, f] = await Promise.allSettled([api.adminHome(), api.adminFinancial()])
  if (h.status === 'fulfilled') {
    const d = h.value?.data ?? h.value ?? {}
    const fin = d.financial ?? d.Financial ?? {}
    stats.online = Number(pick(d, ['onlinePlayers', 'OnlinePlayers', 'online', 'Online'], 0))
    stats.accounts = Number(pick(d, ['totalAccounts', 'TotalAccounts', 'accounts', 'Accounts'], 0))
    stats.donations = Number(pick(fin, ['completedOrders', 'CompletedOrders'], pick(d, ['totalDonations', 'TotalDonations', 'donations', 'Donations'], 0)))
    stats.revenue = Number(pick(fin, ['totalRevenueUsd', 'TotalRevenueUsd'], stats.revenue))
  }
  if (f.status === 'fulfilled') {
    const d = f.value?.data ?? f.value ?? {}
    stats.revenue = Number(pick(d, ['totalRevenueUsd', 'TotalRevenueUsd', 'totalRevenue', 'TotalRevenue', 'revenue', 'Revenue'], stats.revenue))
    stats.donations = Number(pick(d, ['completedOrders', 'CompletedOrders'], stats.donations))
  }
})
</script>

<style scoped>
.kpi-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(210px, 1fr)); gap: 16px; }
.kpi-card { padding: 22px; display: flex; flex-direction: column; gap: 6px; }
.kpi-val { font-family: var(--font-display); font-size: 28px; font-weight: 800; color: #fff6dc; }
.kpi-lbl { font-size: 12px; color: var(--text-muted); text-transform: uppercase; letter-spacing: 0.08em; }
.quick-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(230px, 1fr)); gap: 16px; }
.q-tile { padding: 22px; display: flex; flex-direction: column; gap: 6px; transition: 0.2s; }
.q-tile:hover { transform: translateY(-3px); border-color: var(--gold-200); }
.q-tile span { font-size: 12.5px; color: var(--text-secondary); }
</style>
