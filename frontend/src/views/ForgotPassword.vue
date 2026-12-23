<template>
  <div class="auth-page container">
    <div class="panel-ornate auth-card">
      <h1 class="font-display text-gradient-gold" style="margin: 0 0 6px; text-align: center">Forgot Password</h1>
      <p style="text-align: center; color: var(--text-muted); font-size: 13.5px; margin: 0 0 22px">
        Enter your account email and we will send a password reset link.
      </p>
      <form @submit.prevent="submit">
        <div class="form-group">
          <label class="form-label">Email Address</label>
          <input v-model="email" type="email" class="input" placeholder="you@example.com" required />
        </div>
        <button class="btn btn-gold" style="width: 100%" :disabled="busy">
          {{ busy ? 'Sending...' : 'Send Reset Link' }}
        </button>
      </form>
      <div v-if="msg" class="ok-msg">{{ msg }}</div>
      <div style="text-align: center; margin-top: 16px; font-size: 13px">
        <router-link to="/login" class="text-gold">← Back to Login</router-link>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue'
import { api } from '@/api/client'
import { useSiteStore } from '@/stores/site'

const site = useSiteStore()
const email = ref('')
const busy = ref(false)
const msg = ref('')

async function submit() {
  busy.value = true
  try {
    const res = await api.forgotPassword({ email: email.value.trim(), Email: email.value.trim() })
    msg.value = res?.message || 'If that email exists, a reset link has been sent.'
    site.notify('Reset request submitted.', 'success')
  } catch (err: any) {
    site.notify(err.message || 'Request failed.', 'error')
  } finally {
    busy.value = false
  }
}
</script>

<style scoped>
.auth-page { padding: 72px 20px; display: flex; justify-content: center; }
.auth-card { width: 100%; max-width: 440px; padding: 34px 30px; }
.ok-msg { margin-top: 14px; padding: 10px 12px; border-radius: 6px; background: rgba(16,185,129,0.14); border: 1px solid rgba(16,185,129,0.4); color: #6ee7b7; font-size: 13px; }
</style>
