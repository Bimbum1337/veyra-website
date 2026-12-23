<template>
  <div class="page-section container">
    <div style="margin-bottom: 16px">
      <router-link to="/ranking" class="btn btn-obsidian btn-sm">
        <ArrowLeft :size="14" /> Back to Rankings
      </router-link>
    </div>

    <div class="page-header">
      <div class="page-eyebrow"><Shield :size="13" /> Union Alliance</div>
      <h1 class="page-title">{{ unionName }}</h1>
      <p class="page-subtitle">Allied guilds united under one banner for Fortress War dominance.</p>
    </div>

    <div v-if="loading" class="panel-ornate" style="padding: 60px; text-align: center">
      <div class="font-display text-gold">Loading Union Alliance...</div>
    </div>

    <div v-else-if="guilds.length" class="union-grid">
      <router-link
        v-for="(g, i) in guilds"
        :key="i"
        :to="'/ranking/guild/' + encodeURIComponent(pick(g, ['name', 'Name', 'guildName', 'GuildName'], ''))"
        class="panel-ornate ally-card"
      >
        <img :src="getGuildCrestUrl(pick(g, ['crestBase64', 'CrestBase64', 'crest', 'Crest', 'guildCrest', 'GuildCrest'])) || '/assets/veyra/veyra_icon_emblem.jpg'" class="ally-crest" alt="Crest" />
        <div style="flex: 1">
          <div class="font-display text-gold" style="font-size: 18px">{{ pick(g, ['name', 'Name', 'guildName', 'GuildName'], 'Guild') }}</div>
          <div style="font-size: 12.5px; color: var(--text-secondary); margin-top: 4px">
            Master: {{ pick(g, ['master', 'Master', 'leader', 'Leader'], '—') }} •
            {{ formatNumber(pick(g, ['members', 'Members', 'memberCount', 'MemberCount'], 0)) }} Members
          </div>
          <div class="badge badge-gold" style="margin-top: 8px">Lv. {{ pick(g, ['level', 'Level'], 1) }}</div>
        </div>
      </router-link>
    </div>

    <div v-else class="panel-ornate empty-state" style="padding: 60px">
      <h3>Union Not Found</h3>
      <p>No allied guilds were found for union ID #{{ route.params.id }}.</p>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { ArrowLeft, Shield } from 'lucide-vue-next'
import { api } from '@/api/client'
import { formatNumber, getGuildCrestUrl, pick } from '@/utils/format'

const route = useRoute()
const loading = ref(true)
const data = ref<any>(null)

const unionName = computed(() => pick(data.value, ['name', 'Name', 'unionName', 'UnionName'], `Union #${route.params.id}`))
const guilds = computed<any[]>(() => pick(data.value, ['guilds', 'Guilds', 'allies', 'Allies', 'members', 'Members'], []) || [])

async function load(id: string) {
  if (!id) return
  loading.value = true
  try {
    const res = await api.unionDetail(id)
    data.value = res?.data ?? res?.Data ?? res
  } catch {
    data.value = null
  } finally {
    loading.value = false
  }
}

watch(() => route.params.id, (id) => load(String(id || '')), { immediate: true })
</script>

<style scoped>
.union-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(300px, 1fr));
  gap: 18px;
}
.ally-card {
  display: flex;
  align-items: center;
  gap: 16px;
  padding: 20px;
  transition: transform 0.2s ease, border-color 0.2s ease;
}
.ally-card:hover { transform: translateY(-4px); border-color: var(--gold-200); }
.ally-crest {
  width: 68px;
  height: 68px;
  border-radius: 10px;
  border: 1px solid var(--border-gold);
  object-fit: cover;
  background: #060910;
}
</style>
