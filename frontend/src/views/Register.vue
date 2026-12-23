<template>
  <div class="auth-page container">
    <div class="panel-ornate auth-card">
      <div class="auth-head">
        <img src="/assets/veyra/veyra_icon_emblem.jpg" alt="Veyra" class="auth-emblem" />
        <h1 class="font-display text-gradient-gold">{{ t('veyra.auth.createTitle') }}</h1>
        <p>{{ t('veyra.auth.createSub') }}</p>
      </div>

      <div v-if="done" class="success-box">
        <CheckCircle2 :size="40" style="color: #34d399; margin: 0 auto 10px" />
        <h3 class="font-display text-gold">Account Created!</h3>
        <p>Please check your email inbox to verify your account before entering the realm.</p>
        <div style="display: flex; gap: 10px; justify-content: center; margin-top: 16px; flex-wrap: wrap">
          <button class="btn btn-obsidian btn-sm" @click="resend" :disabled="resending">
            {{ resending ? 'Sending...' : 'Resend Verification' }}
          </button>
          <router-link to="/login" class="btn btn-gold btn-sm">Sign In</router-link>
        </div>
      </div>

      <form v-else @submit.prevent="submit">
        <div class="form-group">
          <label class="form-label">{{ t('veyra.auth.username') }}</label>
          <input v-model="form.username" type="text" class="input" placeholder="4–16 alphanumeric chars" required />
        </div>
        <div class="form-group">
          <label class="form-label">{{ t('veyra.auth.email') }}</label>
          <input v-model="form.email" type="email" class="input" placeholder="you@example.com" required />
        </div>
        <div class="form-group">
          <label class="form-label">{{ t('veyra.auth.password') }}</label>
          <input v-model="form.password" type="password" class="input" placeholder="Minimum 6 characters" required />
          <div class="strength-bar">
            <div class="strength-fill" :class="strength.cls" :style="{ width: strength.pct + '%' }"></div>
          </div>
          <div class="strength-lbl">{{ strength.label }}</div>
        </div>
        <div class="form-group">
          <label class="form-label">{{ t('veyra.auth.confirmPassword') }}</label>
          <input v-model="form.confirmPassword" type="password" class="input" placeholder="Re-enter password" required />
        </div>
        <div class="form-group">
          <label class="form-label">Security CAPTCHA</label>
          <div class="captcha-row">
            <img v-if="captchaUrl" :src="captchaUrl" class="captcha-img" alt="CAPTCHA" @click="loadCaptcha" />
            <div v-else class="captcha-img placeholder">Loading...</div>
            <button type="button" class="btn btn-obsidian btn-sm" @click="loadCaptcha">
              <RefreshCw :size="14" />
            </button>
          </div>
          <input v-model="form.captcha" type="text" class="input" placeholder="Enter characters above" style="margin-top: 8px" />
        </div>

        <label class="agree-row">
          <input v-model="agreed" type="checkbox" required />
          <span>I agree to the <router-link to="/terms" class="text-gold">Terms of Service</router-link> &amp; <router-link to="/privacy" class="text-gold">Privacy Policy</router-link>.</span>
        </label>

        <div v-if="errorMsg" class="auth-err">{{ errorMsg }}</div>

        <button type="submit" class="btn btn-gold" style="width: 100%; margin-top: 10px" :disabled="busy">
          {{ busy ? 'Forging Account...' : 'Create Free Account' }}
        </button>
      </form>

      <div class="auth-links" style="justify-content: center; gap: 6px">
        <span style="color: var(--text-muted)">Already registered?</span>
        <router-link to="/login">Sign In</router-link>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { CheckCircle2, RefreshCw } from 'lucide-vue-next'
import { api, fetchCaptcha } from '@/api/client'
import { useSiteStore } from '@/stores/site'

const site = useSiteStore()
const { t } = useI18n()
const form = reactive({ username: '', email: '', password: '', confirmPassword: '', captcha: '' })
const agreed = ref(false)
const captchaId = ref('')
const captchaUrl = ref('')
const busy = ref(false)
const done = ref(false)
const resending = ref(false)
const errorMsg = ref('')

const strength = computed(() => {
  const p = form.password
  let score = 0
  if (p.length >= 6) score += 25
  if (p.length >= 10) score += 25
  if (/[A-Z]/.test(p) && /[a-z]/.test(p)) score += 20
  if (/\d/.test(p)) score += 15
  if (/[^A-Za-z0-9]/.test(p)) score += 15
  if (!p) return { pct: 0, label: '', cls: '' }
  if (score >= 80) return { pct: 100, label: 'Strong', cls: 'strong' }
  if (score >= 50) return { pct: 65, label: 'Medium', cls: 'mid' }
  return { pct: 35, label: 'Weak', cls: 'weak' }
})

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
  errorMsg.value = ''
  if (form.password !== form.confirmPassword) {
    errorMsg.value = 'Passwords do not match.'
    return
  }
  busy.value = true
  try {
    await api.register({
      username: form.username.trim(),
      email: form.email.trim(),
      password: form.password,
      countryCode: 'US',
      captchaToken: captchaId.value,
      captchaCode: form.captcha.trim()
    })
    done.value = true
    site.notify('Account created successfully!', 'success')
  } catch (err: any) {
    errorMsg.value = err.message || 'Registration failed.'
    loadCaptcha()
  } finally {
    busy.value = false
  }
}

async function resend() {
  resending.value = true
  try {
    await api.resendVerification({ email: form.email.trim(), Email: form.email.trim() })
    site.notify('Verification email sent!', 'success')
  } catch (err: any) {
    site.notify(err.message || 'Could not resend verification.', 'error')
  } finally {
    resending.value = false
  }
}

onMounted(loadCaptcha)
</script>

<style scoped>
.auth-page { padding: 54px 20px 90px; display: flex; justify-content: center; }
.auth-card { width: 100%; max-width: 470px; padding: 34px 30px; }
.auth-head { text-align: center; margin-bottom: 24px; }
.auth-emblem { width: 58px; height: 58px; border-radius: 12px; border: 1px solid var(--border-gold); margin: 0 auto 12px; }
.auth-head h1 { margin: 0; font-size: 26px; }
.auth-head p { margin: 4px 0 0; font-size: 13.5px; color: var(--text-muted); }
.strength-bar { height: 5px; background: rgba(255,255,255,0.08); border-radius: 99px; margin-top: 7px; overflow: hidden; }
.strength-fill { height: 100%; transition: width 0.25s ease; }
.strength-fill.weak { background: #ef4444; }
.strength-fill.mid { background: #f59e0b; }
.strength-fill.strong { background: #10b981; }
.strength-lbl { font-size: 11px; color: var(--text-muted); margin-top: 3px; }
.captcha-row { display: flex; gap: 8px; align-items: center; }
.captcha-img { height: 44px; flex: 1; border-radius: 6px; border: 1px solid rgba(217,164,65,0.3); background: #0a0f1c; object-fit: contain; cursor: pointer; }
.captcha-img.placeholder { display: flex; align-items: center; justify-content: center; font-size: 12px; color: var(--text-muted); }
.agree-row { display: flex; gap: 9px; align-items: flex-start; font-size: 12.5px; color: var(--text-secondary); margin: 12px 0; cursor: pointer; }
.auth-err { margin: 10px 0; padding: 10px 12px; border-radius: 6px; background: rgba(239,68,68,0.14); border: 1px solid rgba(239,68,68,0.45); color: #fca5a5; font-size: 13px; }
.auth-links { display: flex; margin-top: 18px; font-size: 13px; color: var(--gold-200); }
.success-box { text-align: center; padding: 18px 0; }
.success-box p { color: var(--text-secondary); font-size: 14px; }
</style>
