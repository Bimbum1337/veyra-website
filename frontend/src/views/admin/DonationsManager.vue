<template>
  <div>
    <h1 class="font-display text-gradient-gold" style="margin: 0 0 20px">Donations &amp; Logs</h1>

    <div class="panel-ornate" style="margin-bottom: 22px">
      <div class="panel-header"><h3 class="panel-title">Payment Providers</h3></div>
      <div class="table-wrap">
        <table class="mmo-table">
          <thead><tr><th>Provider</th><th>Code</th><th>Status</th></tr></thead>
          <tbody>
            <tr v-for="p in providers" :key="pick(p, ['providerCode', 'ProviderCode', 'id', 'Id', 'name', 'Name'])">
              <td style="font-weight: 700">{{ pick(p, ['displayName', 'DisplayName', 'name', 'Name', 'providerCode', 'ProviderCode']) }}</td>
              <td><code>{{ pick(p, ['providerCode', 'ProviderCode', 'code', 'Code'], '—') }}</code></td>
              <td><span class="badge" :class="pick(p, ['isEnabled', 'IsEnabled', 'enabled', 'Enabled', 'isActive', 'IsActive'], true) ? 'badge-online' : 'badge-offline'">{{ pick(p, ['isEnabled', 'IsEnabled', 'enabled', 'Enabled', 'isActive', 'IsActive'], true) ? 'Active' : 'Disabled' }}</span></td>
            </tr>
            <tr v-if="!providers.length"><td colspan="3" style="text-align: center; padding: 24px; color: var(--text-muted)">No providers configured yet.</td></tr>
          </tbody>
        </table>
      </div>
    </div>

    <div class="panel-ornate">
      <div class="panel-header"><h3 class="panel-title">Recent Donation Logs</h3></div>
      <div class="table-wrap">
        <table class="mmo-table">
          <thead><tr><th>Account</th><th>Provider</th><th>Amount</th><th>Silk</th><th>Status</th><th>Date</th></tr></thead>
          <tbody>
            <tr v-for="(l, i) in logs" :key="i">
              <td>{{ pick(l, ['username', 'Username', 'user', 'User']) || ('JID #' + pick(l, ['userJid', 'UserJid'], '—')) }}</td>
              <td>{{ pick(l, ['providerCode', 'ProviderCode', 'provider', 'Provider'], '—') }}</td>
              <td class="tabular text-gold">${{ formatNumber(pick(l, ['amountUsd', 'AmountUsd', 'amount', 'Amount'], 0)) }}</td>
              <td class="tabular">{{ formatNumber(pick(l, ['silkAmount', 'SilkAmount'], 0)) }}</td>
              <td><span class="badge badge-gold">{{ pick(l, ['status', 'Status'], 'Completed') }}</span></td>
              <td>{{ formatDateTime(pick(l, ['createdAtUtc', 'CreatedAtUtc', 'createdAt', 'CreatedAt', 'date', 'Date'])) }}</td>
            </tr>
            <tr v-if="!logs.length"><td colspan="6" style="text-align: center; padding: 24px; color: var(--text-muted)">No donation logs recorded yet.</td></tr>
          </tbody>
        </table>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { api } from '@/api/client'
import { extractArray, formatDateTime, formatNumber, pick } from '@/utils/format'

const providers = ref<any[]>([])
const logs = ref<any[]>([])

onMounted(async () => {
  const [p, l] = await Promise.allSettled([api.adminDonationProviders(), api.adminDonateLogs()])
  if (p.status === 'fulfilled') providers.value = extractArray(p.value)
  if (l.status === 'fulfilled') logs.value = extractArray(l.value)
})
</script>
