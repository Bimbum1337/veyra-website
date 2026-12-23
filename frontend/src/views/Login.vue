<template>
  <div class="auth-page container">
    <div class="panel-ornate auth-card">
      <div class="auth-head">
        <img src="/assets/veyra/veyra_icon_emblem.jpg" alt="Veyra" class="auth-emblem" />
        <h1 class="font-display text-gradient-gold">{{ t('veyra.auth.signInTitle') }}</h1>
        <p>{{ t('veyra.auth.signInSub') }}</p>
      </div>

      <form @submit.prevent="submit">
        <div class="form-group">
          <label class="form-label">{{ t('veyra.auth.username') }}</label>
          <input v-model="username" type="text" class="input" placeholder="Your account ID" required autocomplete="username" />
        </div>
        <div class="form-group">
          <label class="form-label">{{ t('veyra.auth.password') }}</label>
          <input v-model="password" type="password" class="input" placeholder="••••••••" required autocomplete="current-password" />
        </div>
        <div class="form-group">
          <label class="form-label">{{ t('veyra.auth.captcha') }}</label>
          <div class="captcha-row">
            <img v-if="captchaUrl" :src="captchaUrl" class="captcha-img" alt="CAPTCHA" @click="loadCaptcha" title="Click to refresh" />
            <div v-else class="captcha-img placeholder">Loading...</div>
            <button type="button" class="btn btn-obsidian btn-sm" @click="loadCaptcha" title="Refresh">
              <RefreshCw :size="14" />
            </button>
          </div>
          <input v-model="captchaCode" type="text" class="input" placeholder="Enter characters shown above" style="margin-top: 8px" />
        </div>

        <div v-if="errorMsg" class="auth-err">{{ errorMsg }}</div>

        <button type="submit" class="btn btn-gold" style="width: 100%; margin-top: 6px" :disabled="busy">
          {{ busy ? 'Signing In...' : t('veyra.auth.enterPortal') }}
        </button>
      </form>

      <div class="auth-links">
        <router-link to="/forgot-password">{{ t('veyra.auth.forgotPassword') }}</router-link>
        <router-link to="/register">{{ t('veyra.home.createAccount') }}</router-link>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { RefreshCw } from 'lucide-vue-next'
import { fetchCaptcha } from '@/api/client'
import { useAuthStore } from '@/stores/auth'
import { useSiteStore } from '@/stores/site'

const auth = useAuthStore()
const site = useSiteStore()
const { t } = useI18n()
const router = useRouter()
const route = useRoute()

const username = ref('')
const password = ref('')
const captchaCode = ref('')
const captchaId = ref('')
const captchaUrl = ref('')
const busy = ref(false)
const errorMsg = ref('')

async function loadCaptcha() {
  try {
    const c = await fetchCaptcha()
    captchaId.value = c.id
    captchaUrl.value = c.imageUrl
  } catch {
    captchaUrl.value = ''
  }
}

async function submit() {
  busy.value = true
  errorMsg.value = ''
  try {
    await auth.login({
      username: username.value.trim(),
      password: password.value,
      captcha: captchaCode.value.trim(),
      captchaId: captchaId.value
    })
    site.notify(`Welcome back, ${auth.username}!`, 'success')
    const redir = String(route.query.redirect || '')
    if (redir) router.push(redir)
    else if (auth.isAdmin) router.push('/admin/dashboard')
    else if (auth.isReseller) router.push('/reseller/dashboard')
    else router.push('/dashboard')
  } catch (err: any) {
    errorMsg.value = err.message || 'Invalid credentials.'
    loadCaptcha()
  } finally {
    busy.value = false
  }
}

onMounted(loadCaptcha)
</script>

<style scoped>
.auth-page { padding: 64px 20px 90px; display: flex; justify-content: center; }
.auth-card { width: 100%; max-width: 440px; padding: 34px 30px; }
.auth-head { text-align: center; margin-bottom: 24px; }
.auth-emblem { width: 58px; height: 58px; border-radius: 12px; border: 1px solid var(--border-gold); margin: 0 auto 12px; box-shadow: var(--shadow-gold); }
.auth-head h1 { margin: 0; font-size: 26px; }
.auth-head p { margin: 4px 0 0; font-size: 13.5px; color: var(--text-muted); }
.captcha-row { display: flex; gap: 8px; align-items: center; }
.captcha-img {
  height: 44px;
  flex: 1;
  border-radius: 6px;
  border: 1px solid rgba(217,164,65,0.3);
  background: #0a0f1c;
  object-fit: contain;
  cursor: pointer;
}
.captcha-img.placeholder { display: flex; align-items: center; justify-content: center; font-size: 12px; color: var(--text-muted); }
.auth-err {
  margin: 10px 0;
  padding: 10px 12px;
  border-radius: 6px;
  background: rgba(239, 68, 68, 0.14);
  border: 1px solid rgba(239, 68, 68, 0.45);
  color: #fca5a5;
  font-size: 13px;
}
.auth-links {
  display: flex;
  justify-content: space-between;
  margin-top: 18px;
  font-size: 13px;
  color: var(--gold-200);
}
</style>
