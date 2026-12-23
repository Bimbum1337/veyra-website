<template>
  <div class="page-section container">
    <div class="page-header">
      <div class="page-eyebrow"><Swords :size="13" /> Imperial Championship</div>
      <h1 class="page-title">PvP Tournament</h1>
      <p class="page-subtitle">INT &amp; STR single-elimination brackets, live arena matches, season leaderboards, and past champions.</p>
    </div>

    <div class="t-tabs">
      <button :class="{ active: tab === 'brackets' }" @click="tab = 'brackets'">Live Brackets</button>
      <button :class="{ active: tab === 'leaderboard' }" @click="tab = 'leaderboard'">Leaderboard</button>
      <button :class="{ active: tab === 'history' }" @click="tab = 'history'">History</button>
    </div>

    <!-- Brackets -->
    <template v-if="tab === 'brackets'">
      <div v-if="loading" class="skeleton" style="height: 280px"></div>
      <div v-else-if="hasTournament" class="bracket-grid">
        <div class="panel-ornate">
          <div class="panel-header"><h3 class="panel-title">INT Division</h3></div>
          <div class="panel-body">
            <div v-for="(m, i) in intMatches" :key="'i'+i" class="match-card">
              <div class="m-top">
                <span class="badge badge-gold" style="font-size: 9.5px">R{{ pick(m, ['round', 'Round'], 1) }}</span>
                <span style="font-size: 10.5px; color: var(--text-muted)">{{ pick(m, ['matchStatus', 'MatchStatus'], 'Pending') }}</span>
              </div>
              <div class="m-players">
                <span class="m-player" :class="{ winner: isWinner(m, 'A') }">{{ pick(m, ['teamALeader', 'TeamALeader', 'player1', 'Player1', 'char1', 'Char1'], 'TBD') }}</span>
                <span class="m-vs">VS</span>
                <span class="m-player" :class="{ winner: isWinner(m, 'B') }">{{ pick(m, ['teamBLeader', 'TeamBLeader', 'player2', 'Player2', 'char2', 'Char2'], 'TBD') }}</span>
              </div>
            </div>
            <div v-if="!intMatches.length" class="mini-empty">No INT matches scheduled yet.</div>
          </div>
        </div>
        <div class="panel-ornate">
          <div class="panel-header"><h3 class="panel-title">STR Division</h3></div>
          <div class="panel-body">
            <div v-for="(m, i) in strMatches" :key="'s'+i" class="match-card">
              <div class="m-top">
                <span class="badge badge-gold" style="font-size: 9.5px">R{{ pick(m, ['round', 'Round'], 1) }}</span>
                <span style="font-size: 10.5px; color: var(--text-muted)">{{ pick(m, ['matchStatus', 'MatchStatus'], 'Pending') }}</span>
              </div>
              <div class="m-players">
                <span class="m-player" :class="{ winner: isWinner(m, 'A') }">{{ pick(m, ['teamALeader', 'TeamALeader', 'player1', 'Player1', 'char1', 'Char1'], 'TBD') }}</span>
                <span class="m-vs">VS</span>
                <span class="m-player" :class="{ winner: isWinner(m, 'B') }">{{ pick(m, ['teamBLeader', 'TeamBLeader', 'player2', 'Player2', 'char2', 'Char2'], 'TBD') }}</span>
              </div>
            </div>
            <div v-if="!strMatches.length" class="mini-empty">No STR matches scheduled yet.</div>
          </div>
        </div>
      </div>
      <div v-else class="panel-ornate empty-state" style="padding: 74px 20px">
        <Trophy :size="44" class="text-gold" />
        <h3 class="font-display text-gradient-gold">No Active Tournament</h3>
        <p>The Imperial Arena is preparing the next INT &amp; STR championship bracket. Check News &amp; Discord for registration dates!</p>
      </div>
    </template>

    <!-- Leaderboard -->
    <div v-else-if="tab === 'leaderboard'" class="panel-ornate">
      <div v-if="leaderboard.length" class="table-wrap">
        <table class="mmo-table">
          <thead><tr><th>#</th><th>Warrior</th><th>Wins</th><th>Kills / Deaths</th></tr></thead>
          <tbody>
            <tr v-for="(r, i) in leaderboard" :key="i">
              <td class="tabular">#{{ i + 1 }}</td>
              <td style="font-weight: 700">{{ pick(r, ['charName', 'CharName', 'name', 'Name'], 'Warrior') }}</td>
              <td class="tabular text-gold">{{ formatNumber(pick(r, ['matchWins', 'MatchWins', 'wins', 'Wins'], 0)) }}</td>
              <td class="tabular">{{ formatNumber(pick(r, ['totalKills', 'TotalKills', 'points', 'Points', 'score', 'Score'], 0)) }} / {{ formatNumber(pick(r, ['totalDeaths', 'TotalDeaths'], 0)) }}</td>
            </tr>
          </tbody>
        </table>
      </div>
      <div v-else class="empty-state" style="padding: 56px">No tournament leaderboard entries yet.</div>
    </div>

    <!-- History -->
    <div v-else class="panel-ornate">
      <div v-if="history.length" class="table-wrap">
        <table class="mmo-table">
          <thead><tr><th>Tournament</th><th>Status</th><th>INT Champion</th><th>STR Champion</th><th>Date</th></tr></thead>
          <tbody>
            <tr v-for="(h, i) in history" :key="i">
              <td>#{{ pick(h, ['tournamentId', 'TournamentId'], i + 1) }} ({{ pick(h, ['matchSize', 'MatchSize'], 1) }}v{{ pick(h, ['matchSize', 'MatchSize'], 1) }})</td>
              <td><span class="badge badge-gold">{{ pick(h, ['status', 'Status', 'division', 'Division', 'type', 'Type'], 'Completed') }}</span></td>
              <td class="text-gold" style="font-weight: 700">{{ pick(h, ['intChampion', 'IntChampion', 'winner', 'Winner', 'champion', 'Champion'], '—') }}</td>
              <td class="text-gold" style="font-weight: 700">{{ pick(h, ['strChampion', 'StrChampion'], '—') }}</td>
              <td>{{ formatDate(pick(h, ['endedAt', 'EndedAt', 'date', 'Date'])) }}</td>
            </tr>
          </tbody>
        </table>
      </div>
      <div v-else class="empty-state" style="padding: 56px">No past tournaments recorded yet.</div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { Swords, Trophy } from 'lucide-vue-next'
import { api } from '@/api/client'
import { extractArray, formatDate, formatNumber, pick } from '@/utils/format'

const tab = ref<'brackets' | 'leaderboard' | 'history'>('brackets')
const loading = ref(true)
const tournament = ref<any>(null)
const leaderboard = ref<any[]>([])
const history = ref<any[]>([])

const bracketList = computed<any[]>(() => pick(tournament.value, ['bracket', 'Bracket'], []) || [])
const intMatches = computed<any[]>(() => {
  const explicit = pick<any[]>(tournament.value, ['intMatches', 'IntMatches', 'intBracket', 'IntBracket'], [])
  if (Array.isArray(explicit) && explicit.length) return explicit
  return bracketList.value.filter((m) => String(pick(m, ['bracketClass', 'BracketClass'], '')).toUpperCase() === 'INT')
})
const strMatches = computed<any[]>(() => {
  const explicit = pick<any[]>(tournament.value, ['strMatches', 'StrMatches', 'strBracket', 'StrBracket'], [])
  if (Array.isArray(explicit) && explicit.length) return explicit
  return bracketList.value.filter((m) => String(pick(m, ['bracketClass', 'BracketClass'], '')).toUpperCase() === 'STR')
})
const hasTournament = computed(() =>
  Boolean(tournament.value && (pick(tournament.value, ['activeTournament', 'ActiveTournament']) || intMatches.value.length || strMatches.value.length))
)
function isWinner(m: any, side: 'A' | 'B') {
  const w = String(pick(m, ['winnerLeader', 'WinnerLeader'], '')).trim()
  if (!w) return false
  const candidate = String(pick(m, side === 'A' ? ['teamALeader', 'TeamALeader'] : ['teamBLeader', 'TeamBLeader'], '')).trim()
  return candidate !== '' && candidate === w
}

onMounted(async () => {
  const [t, l, h] = await Promise.allSettled([
    api.pvpTournament(),
    api.pvpLeaderboard(),
    api.pvpHistory()
  ])
  if (t.status === 'fulfilled') tournament.value = t.value?.data ?? t.value?.Data ?? t.value
  if (l.status === 'fulfilled') leaderboard.value = extractArray(l.value)
  if (h.status === 'fulfilled') history.value = extractArray(h.value)
  loading.value = false
})
</script>

<style scoped>
.t-tabs { display: flex; justify-content: center; gap: 10px; margin-bottom: 24px; flex-wrap: wrap; }
.t-tabs button {
  padding: 9px 20px;
  border-radius: 999px;
  border: 1px solid rgba(255,255,255,0.12);
  background: rgba(11, 15, 26, 0.78);
  color: var(--text-secondary);
  font-family: var(--font-display);
  font-size: 11.5px;
  font-weight: 700;
  letter-spacing: 0.1em;
  text-transform: uppercase;
  cursor: pointer;
}
.t-tabs button.active {
  background: linear-gradient(135deg, #f5d487, #d9a441);
  color: #0b0d14;
  border-color: #fff0c2;
}
.bracket-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 20px; }
.match-card {
  display: flex;
  flex-direction: column;
  gap: 8px;
  padding: 12px 14px;
  border-radius: 8px;
  background: rgba(255,255,255,0.03);
  border: 1px solid rgba(217,164,65,0.2);
  margin-bottom: 10px;
}
.m-top { display: flex; justify-content: space-between; align-items: center; }
.m-players { display: flex; justify-content: space-between; align-items: center; gap: 10px; }
.m-player { font-weight: 700; color: #f4f1ea; }
.m-player.winner { color: #ffd166; }
.m-vs { font-family: var(--font-display); color: var(--gold-200); font-size: 12px; }
.mini-empty { text-align: center; padding: 24px; color: var(--text-muted); font-size: 13px; }
@media (max-width: 820px) { .bracket-grid { grid-template-columns: 1fr; } }
</style>
