<template>
  <div class="auth-page container">
    <div class="panel-ornate auth-card">
      <h1 class="font-display text-gradient-gold" style="margin: 0 0 6px; text-align: center">Reset Password</h1>
      <p style="text-align: center; color: var(--text-muted); font-size: 13.5px; margin: 0 0 22px">
        Choose a strong new password for your Veyra Online account.
      </p>
      <form @submit.prevent="submit">
        <div class="form-group">
          <label class="form-label">New Password</label>
          <input v-model="password" type="password" class="input" minlength="6" required />
        </div>
        <div class="form-group">
          <label class="form-label">Confirm New Password</label>
          <input v-model="confirm" type="password" class="input" minlength="6" required />
        </div>
        <button class="btn btn-gold" style="width: 100%" :disabled="busy">
          {{ busy ? 'Updating...' : 'Update Password' }}
        </button>
      </form>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { api } from '@/api/client'
import { useSiteStore } from '@/stores/site'

const route = useRoute()
const router = useRouter()
const site = useSiteStore()
const password = ref('')
const confirm = ref('')
const busy = ref(false)

async function submit() {
  if (password.value !== confirm.value) {
    site.notify('Passwords do not match.', 'error')
    return
  }
  busy.value = true
  try {
    const token = String(route.query.token || route.query.Token || '')
    await api.resetPassword({ token, Token: token, newPassword: password.value, NewPassword: password.value, password: password.value })
    site.notify('Password reset! Please sign in.', 'success')
    router.push('/login')
  } catch (err: any) {
    site.notify(err.message || 'Password reset failed.', 'error')
  } finally {
    busy.value = false
  }
}
</script>

<style scoped>
.auth-page { padding: 72px 20px; display: flex; justify-content: center; }
.auth-card { width: 100%; max-width: 440px; padding: 34px 30px; }
</style>
