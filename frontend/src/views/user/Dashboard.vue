<template>
  <div class="page-section container">
    <div class="dash-top">
      <div>
        <div class="page-eyebrow">Warrior Portal</div>
        <h1 class="font-display text-gradient-gold" style="margin: 0; font-size: 30px">
          Welcome, {{ auth.username }}
        </h1>
      </div>
      <div class="silk-pills">
        <div class="sp-box"><span>Silk</span><strong class="tabular text-gold">{{ formatNumber(silk.own) }}</strong></div>
        <div class="sp-box"><span>Gift Silk</span><strong class="tabular" style="color: #7dd3fc">{{ formatNumber(silk.gift) }}</strong></div>
        <div class="sp-box"><span>Silk Points</span><strong class="tabular" style="color: #d8b4fe">{{ formatNumber(silk.point) }}</strong></div>
      </div>
    </div>

    <div class="dash-tabs">
      <button v-for="t in tabs" :key="t.key" :class="{ active: activeTab === t.key }" @click="activeTab = t.key">
        <component :is="t.icon" :size="15" /> {{ t.label }}
      </button>
    </div>

    <!-- Overview -->
    <div v-if="activeTab === 'overview'" class="ov-grid">
      <div class="panel-ornate ov-card">
        <div class="panel-header"><h3 class="panel-title">Account Summary</h3></div>
        <div class="panel-body kv-list">
          <div><span>Username</span><strong>{{ auth.username }}</strong></div>
          <div><span>Email</span><strong>{{ emailDisplay || '—' }}</strong></div>
          <div><span>Role</span><span class="badge badge-gold">{{ auth.displayRole }}</span></div>
          <div><span>Characters</span><strong class="tabular">{{ characters.length }}</strong></div>
        </div>
      </div>
      <div class="panel-ornate ov-card">
        <div class="panel-header"><h3 class="panel-title">Quick Actions</h3></div>
        <div class="panel-body" style="display: flex; flex-direction: column; gap: 10px">
          <button class="btn btn-gold" @click="activeTab = 'donate'">Buy Imperial Silk</button>
          <button class="btn btn-obsidian" @click="activeTab = 'vote'">Vote for Silk Rewards</button>
          <router-link to="/uniques" class="btn btn-arcane">Open Unique Tracker</router-link>
        </div>
      </div>
    </div>

    <!-- Characters -->
    <div v-else-if="activeTab === 'chars'" class="char-grid">
      <router-link
        v-for="(c, i) in characters"
        :key="i"
        :to="'/ranking/player/' + encodeURIComponent(pick(c, ['name', 'Name', 'charName', 'CharName'], ''))"
        class="panel-ornate char-card"
      >
        <img :src="getCharPortrait(pick(c, ['modelId', 'ModelId', 'refObjId', 'RefObjId'], 14717), false)" class="cc-img" alt="Char" @error="(e) => onImgFallback(e, '/assets/images/chars/14717.png')" />
        <div>
          <div class="font-display text-gold" style="font-size: 17px">{{ pick(c, ['name', 'Name', 'charName', 'CharName'], 'Character') }}</div>
          <div style="font-size: 12.5px; color: var(--text-secondary)">Level {{ pick(c, ['level', 'Level', 'curLevel', 'CurLevel'], 1) }}</div>
          <div style="font-size: 12px; color: var(--text-muted)">Gold: {{ formatNumber(pick(c, ['remainGold', 'RemainGold', 'gold', 'Gold'], 0)) }}</div>
        </div>
      </router-link>
      <div v-if="!characters.length" class="panel-ornate empty-state" style="grid-column: 1/-1; padding: 48px">
        No characters found on this account yet. Download the client and forge your warrior!
      </div>
    </div>

    <!-- Donation (8 Providers) -->
    <div v-else-if="activeTab === 'donate'" class="panel-ornate">
      <div class="panel-header"><h3 class="panel-title"><CreditCard :size="15" /> Select Payment Provider</h3></div>
      <div class="panel-body">
        <div class="providers-grid">
          <button
            v-for="p in displayProviders"
            :key="p.key"
            class="prov-card"
            :class="{ active: selectedProvider === p.key }"
            @click="selectProvider(p.key)"
          >
            <img :src="p.img" :alt="p.name" @error="(e) => onImgFallback(e)" />
            <span>{{ p.name }}</span>
          </button>
        </div>

        <div v-if="activePackages.length" class="packages-grid">
          <button
            v-for="pkg in activePackages"
            :key="pkg.id"
            type="button"
            class="pkg-card"
            :class="{ active: selectedPackageId === pkg.id }"
            @click="selectedPackageId = pkg.id"
          >
            <div class="pkg-name">{{ pkg.name }}</div>
            <div class="pkg-silk text-gold tabular">{{ formatNumber(pkg.silk) }} Silk<span v-if="pkg.bonus > 0" class="pkg-bonus"> +{{ formatNumber(pkg.bonus) }}</span></div>
            <div class="pkg-price tabular">${{ pkg.amountUsd }}</div>
          </button>
        </div>

        <div v-if="isEpinProvider" class="epin-row">
          <div class="form-group" style="margin: 0; flex: 1; min-width: 180px">
            <label class="form-label">E-Pin Code</label>
            <input v-model="epinCode" type="text" class="input" placeholder="Enter E-Pin code" />
          </div>
          <div class="form-group" style="margin: 0; flex: 1; min-width: 180px">
            <label class="form-label">E-Pin Password</label>
            <input v-model="epinPassword" type="password" class="input" placeholder="Enter E-Pin password" />
          </div>
        </div>

        <div class="donate-controls">
          <button class="btn btn-gold" :disabled="donating || !selectedPackageId" @click="startDonation">
            {{ donating ? 'Preparing Checkout...' : `Continue with ${selectedProviderName}` }}
          </button>
        </div>
      </div>
    </div>

    <!-- Vote -->
    <div v-else-if="activeTab === 'vote'" class="vote-grid">
      <div v-for="(v, i) in voteSites" :key="i" class="panel-ornate vote-card">
        <h3 class="font-display text-gold">{{ pick(v, ['name', 'Name', 'title', 'Title'], 'Top Site') }}</h3>
        <p style="font-size: 13px; color: var(--text-secondary)">
          Reward: <strong class="text-gold">+{{ formatNumber(pick(v, ['rewardSilk', 'RewardSilk', 'reward', 'Reward'], 0)) }} Silk</strong>
        </p>
        <p v-if="!Boolean(pick<boolean>(v, ['canVote', 'CanVote'], true))" style="font-size: 11.5px; color: var(--text-muted)">
          Cooldown active until {{ pick(v, ['nextVoteAtUtc', 'NextVoteAtUtc']) ? new Date(pick(v, ['nextVoteAtUtc', 'NextVoteAtUtc'])).toLocaleTimeString() : 'later' }}
        </p>
        <button class="btn btn-gold btn-sm" :disabled="!Boolean(pick<boolean>(v, ['canVote', 'CanVote'], true))" @click="castVote(v)">
          {{ !Boolean(pick<boolean>(v, ['canVote', 'CanVote'], true)) ? 'Already Voted' : 'Vote Now' }}
        </button>
      </div>
      <div v-if="!voteSites.length" class="panel-ornate empty-state" style="grid-column: 1/-1; padding: 48px">
        No vote sites are currently active.
      </div>
    </div>

    <!-- Account Settings -->
    <div v-else class="ov-grid">
      <div class="panel-ornate">
        <div class="panel-header"><h3 class="panel-title">Change Password</h3></div>
        <div class="panel-body">
          <form @submit.prevent="changePass">
            <div class="form-group"><label class="form-label">Current Password</label><input v-model="pw.current" type="password" class="input" required /></div>
            <div class="form-group"><label class="form-label">New Password</label><input v-model="pw.next" type="password" class="input" minlength="6" required /></div>
            <button class="btn btn-gold btn-sm" type="submit">Update Password</button>
          </form>
        </div>
      </div>
      <div class="panel-ornate">
        <div class="panel-header"><h3 class="panel-title">Update Email</h3></div>
        <div class="panel-body">
          <form @submit.prevent="changeEmail">
            <div class="form-group"><label class="form-label">New Email</label><input v-model="newEmail" type="email" class="input" required /></div>
            <div class="form-group"><label class="form-label">Current Password</label><input v-model="emailPw" type="password" class="input" required /></div>
            <button class="btn btn-obsidian btn-sm" type="submit">Save Email</button>
          </form>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute } from 'vue-router'
import { Award, CreditCard, LayoutDashboard, Settings, Users } from 'lucide-vue-next'
import { api } from '@/api/client'
import { useAuthStore } from '@/stores/auth'
import { useSiteStore } from '@/stores/site'
import { extractArray, formatNumber, getCharPortrait, onImgFallback, pick } from '@/utils/format'

const auth = useAuthStore()
const site = useSiteStore()
const route = useRoute()

const tabs = [
  { key: 'overview', label: 'Overview', icon: LayoutDashboard },
  { key: 'chars', label: 'Characters', icon: Users },
  { key: 'donate', label: 'Donate', icon: CreditCard },
  { key: 'vote', label: 'Vote', icon: Award },
  { key: 'settings', label: 'Settings', icon: Settings }
]
const activeTab = ref(String(route.query.tab || 'overview'))

const silk = reactive({ own: 0, gift: 0, point: 0 })
const emailDisplay = ref(auth.email)
const characters = ref<any[]>([])
const voteSites = ref<any[]>([])

const staticProviders = [
  { key: 'stripe', name: 'Stripe', img: '/assets/images/donate/stripe.png' },
  { key: 'paypal', name: 'PayPal', img: '/assets/images/donate/paypal.png' },
  { key: 'coinpayments', name: 'CoinPayments', img: '/assets/images/donate/coinpayments.png' },
  { key: 'paymentwall', name: 'Paymentwall', img: '/assets/images/donate/paymentwall.png' },
  { key: 'maxicard', name: 'MaxiCard', img: '/assets/images/donate/maxicard.png' },
  { key: 'hipopay', name: 'HipoPay', img: '/assets/images/donate/hipopay.png' },
  { key: 'hipocard', name: 'HipoCard', img: '/assets/images/donate/hipocard.png' },
  { key: 'fawaterk', name: 'Fawaterk', img: '/assets/images/donate/fawaterk.png' }
]
const defaultPackages = [
  { id: 'pkg_5', name: 'Starter Pouch', amountUsd: 5, silk: 500, bonus: 0 },
  { id: 'pkg_10', name: 'Warrior Chest', amountUsd: 10, silk: 1000, bonus: 100 },
  { id: 'pkg_25', name: 'Commander Vault', amountUsd: 25, silk: 2500, bonus: 350 },
  { id: 'pkg_50', name: 'Imperial Treasury', amountUsd: 50, silk: 5000, bonus: 1000 }
]
const liveProviders = ref<any[]>([])
const selectedProvider = ref('stripe')
const selectedPackageId = ref('pkg_10')
const epinCode = ref('')
const epinPassword = ref('')
const donating = ref(false)

const displayProviders = computed(() => {
  if (liveProviders.value.length) {
    return liveProviders.value.map((lp: any) => {
      const code = String(pick(lp, ['providerCode', 'ProviderCode', 'code', 'Code'], '')).toLowerCase()
      const meta = staticProviders.find((s) => s.key === code)
      return {
        key: code,
        name: pick(lp, ['displayName', 'DisplayName', 'name', 'Name'], meta?.name || code),
        img: meta?.img || `/assets/images/donate/${code}.png`,
        packages: pick<any[]>(lp, ['packages', 'Packages'], []) || []
      }
    })
  }
  return staticProviders.map((p) => ({ ...p, packages: defaultPackages }))
})

const activePackages = computed(() => {
  const found = displayProviders.value.find((p) => p.key === selectedProvider.value)
  return found?.packages?.length ? found.packages : defaultPackages
})
const selectedProviderName = computed(() => displayProviders.value.find((p) => p.key === selectedProvider.value)?.name || 'Provider')
const isEpinProvider = computed(() => selectedProvider.value === 'maxicard' || selectedProvider.value === 'hipocard')

function selectProvider(key: string) {
  selectedProvider.value = key
  const pkgs = displayProviders.value.find((p) => p.key === key)?.packages || defaultPackages
  if (pkgs.length && !pkgs.some((x: any) => x.id === selectedPackageId.value)) {
    selectedPackageId.value = pkgs[0].id
  }
}

const pw = reactive({ current: '', next: '' })
const newEmail = ref('')
const emailPw = ref('')

async function startDonation() {
  donating.value = true
  try {
    const res = await api.initDonation({
      providerCode: selectedProvider.value,
      packageId: selectedPackageId.value,
      epinCode: isEpinProvider.value ? epinCode.value.trim() || undefined : undefined,
      epinPassword: isEpinProvider.value ? epinPassword.value.trim() || undefined : undefined
    })
    const payload = res?.data ?? res ?? {}
    const url = pick<string>(payload, ['redirectUrl', 'RedirectUrl', 'checkoutUrl', 'CheckoutUrl', 'url', 'Url'])
    if (url) window.open(url, '_blank', 'noopener')
    site.notify(pick(payload, ['message', 'Message']) || res?.message || 'Donation checkout initiated!', 'success')
  } catch (err: any) {
    site.notify(err.message || 'Unable to start donation.', 'error')
  } finally {
    donating.value = false
  }
}

async function castVote(v: any) {
  try {
    const siteCode = String(pick(v, ['siteCode', 'SiteCode', 'code', 'Code', 'id', 'Id'], ''))
    await api.submitVote({ siteCode })
    const url = pick<string>(v, ['voteUrl', 'VoteUrl', 'url', 'Url', 'link', 'Link'])
    if (url) window.open(url, '_blank', 'noopener')
    site.notify('Vote registered!', 'success')
  } catch (err: any) {
    site.notify(err.message || 'Vote failed.', 'error')
  }
}

async function changePass() {
  try {
    await api.updatePassword({ currentPassword: pw.current, newPassword: pw.next })
    pw.current = ''
    pw.next = ''
    site.notify('Password updated successfully!', 'success')
  } catch (err: any) {
    site.notify(err.message || 'Could not update password.', 'error')
  }
}

async function changeEmail() {
  try {
    await api.updateEmail({ currentPassword: emailPw.value, newEmail: newEmail.value.trim() })
    emailDisplay.value = newEmail.value.trim()
    newEmail.value = ''
    emailPw.value = ''
    site.notify('Email updated successfully!', 'success')
  } catch (err: any) {
    site.notify(err.message || 'Could not update email.', 'error')
  }
}

onMounted(async () => {
  const [dRes, vRes, donRes] = await Promise.allSettled([api.userDashboard(), api.votes(), api.donations()])
  if (dRes.status === 'fulfilled') {
    const d = dRes.value?.data ?? dRes.value?.Data ?? dRes.value ?? {}
    const u = d.user ?? d.User ?? d
    silk.own = Number(pick(u, ['silkOwn', 'SilkOwn', 'silk', 'Silk'], 0))
    silk.gift = Number(pick(u, ['silkGift', 'SilkGift'], 0))
    silk.point = Number(pick(u, ['silkPoint', 'SilkPoint'], 0))
    emailDisplay.value = pick(u, ['email', 'Email'], emailDisplay.value)
    characters.value = pick<any[]>(d, ['characters', 'Characters', 'chars', 'Chars'], []) || []
    const dashVotes = pick<any[]>(d, ['voteSites', 'VoteSites'], [])
    if (Array.isArray(dashVotes) && dashVotes.length) voteSites.value = dashVotes
  }
  if (vRes.status === 'fulfilled') {
    const sites = extractArray(vRes.value)
    if (sites.length) voteSites.value = sites
  }
  if (donRes.status === 'fulfilled') {
    const dd = donRes.value?.data ?? donRes.value?.Data ?? donRes.value ?? {}
    const provs = pick<any[]>(dd, ['providers', 'Providers'], []) || []
    if (provs.length) {
      liveProviders.value = provs
      const firstCode = String(pick(provs[0], ['providerCode', 'ProviderCode'], 'stripe')).toLowerCase()
      selectProvider(firstCode)
    }
  }
})
</script>

<style scoped>
.dash-top { display: flex; justify-content: space-between; align-items: center; gap: 18px; flex-wrap: wrap; margin-bottom: 24px; }
.silk-pills { display: flex; gap: 10px; flex-wrap: wrap; }
.sp-box {
  padding: 10px 16px;
  border-radius: 9px;
  background: rgba(11,15,26,0.85);
  border: 1px solid rgba(217,164,65,0.3);
  display: flex;
  flex-direction: column;
  min-width: 100px;
}
.sp-box span { font-size: 10px; text-transform: uppercase; letter-spacing: 0.1em; color: var(--text-muted); }
.sp-box strong { font-size: 18px; }

.dash-tabs { display: flex; flex-wrap: wrap; gap: 8px; margin-bottom: 22px; }
.dash-tabs button {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  padding: 9px 16px;
  border-radius: 8px;
  border: 1px solid rgba(255,255,255,0.12);
  background: rgba(11,15,26,0.78);
  color: var(--text-secondary);
  font-family: var(--font-display);
  font-size: 11.5px;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  cursor: pointer;
}
.dash-tabs button.active { background: linear-gradient(135deg, #f5d487, #d9a441); color: #0b0d14; border-color: #fff0c2; }

.ov-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 20px; }
.kv-list { display: flex; flex-direction: column; gap: 12px; }
.kv-list div { display: flex; justify-content: space-between; align-items: center; border-bottom: 1px solid rgba(255,255,255,0.06); padding-bottom: 8px; font-size: 14px; }
.kv-list span:first-child { color: var(--text-muted); }

.char-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(260px, 1fr)); gap: 16px; }
.char-card { display: flex; align-items: center; gap: 14px; padding: 18px; transition: 0.2s; }
.char-card:hover { transform: translateY(-3px); border-color: var(--gold-200); }
.cc-img { width: 58px; height: 58px; border-radius: 10px; object-fit: cover; border: 1px solid var(--border-gold); }

.providers-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(150px, 1fr)); gap: 12px; margin-bottom: 22px; }
.prov-card {
  padding: 16px 12px;
  border-radius: 10px;
  background: rgba(6,9,16,0.8);
  border: 1px solid rgba(255,255,255,0.1);
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 8px;
  cursor: pointer;
  transition: 0.2s;
}
.prov-card img { height: 34px; object-fit: contain; }
.prov-card span { font-size: 12.5px; font-weight: 600; color: var(--text-secondary); }
.prov-card.active { border-color: var(--gold-200); background: rgba(217,164,65,0.14); box-shadow: var(--shadow-gold); }
.packages-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(175px, 1fr)); gap: 12px; margin-bottom: 18px; }
.pkg-card {
  padding: 14px 12px;
  border-radius: 10px;
  background: rgba(6,9,16,0.75);
  border: 1px solid rgba(255,255,255,0.1);
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 4px;
  cursor: pointer;
  transition: 0.2s;
}
.pkg-card.active { border-color: var(--gold-200); background: rgba(217,164,65,0.14); box-shadow: var(--shadow-gold); }
.pkg-name { font-size: 12px; color: var(--text-secondary); font-weight: 600; }
.pkg-silk { font-family: var(--font-display); font-size: 15px; font-weight: 800; }
.pkg-bonus { font-size: 11px; color: #6ee7b7; }
.pkg-price { font-size: 13px; color: #f4f1ea; font-weight: 700; }
.epin-row { display: flex; gap: 12px; flex-wrap: wrap; margin-bottom: 16px; }
.donate-controls { display: flex; align-items: flex-end; gap: 16px; flex-wrap: wrap; }

.vote-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(240px, 1fr)); gap: 16px; }
.vote-card { padding: 22px; text-align: center; }
@media (max-width: 780px) { .ov-grid { grid-template-columns: 1fr; } }
</style>
