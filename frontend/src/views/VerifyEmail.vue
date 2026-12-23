<template>
  <div class="auth-page container">
    <div class="panel-ornate auth-card" style="text-align: center">
      <div v-if="status === 'loading'">
        <div class="font-display text-gold" style="font-size: 20px">Verifying Account...</div>
      </div>
      <div v-else-if="status === 'ok'">
        <CheckCircle2 :size="48" style="color: #34d399; margin: 0 auto 12px" />
        <h1 class="font-display text-gradient-gold" style="margin: 0 0 8px">Email Verified!</h1>
        <p style="color: var(--text-secondary)">{{ message }}</p>
        <router-link to="/login" class="btn btn-gold" style="margin-top: 16px">Proceed to Login</router-link>
      </div>
      <div v-else>
        <XCircle :size="48" style="color: #f87171; margin: 0 auto 12px" />
        <h1 class="font-display text-gold" style="margin: 0 0 8px">Verification Failed</h1>
        <p style="color: var(--text-secondary)">{{ message }}</p>
        <router-link to="/login" class="btn btn-obsidian" style="margin-top: 16px">Back to Login</router-link>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import { CheckCircle2, XCircle } from 'lucide-vue-next'
import { api } from '@/api/client'

const route = useRoute()
const status = ref<'loading' | 'ok' | 'err'>('loading')
const message = ref('')

onMounted(async () => {
  const token = String(route.query.token || route.query.Token || '')
  if (!token) {
    status.value = 'err'
    message.value = 'Missing verification token.'
    return
  }
  try {
    const res = await api.verifyEmail(token)
    status.value = 'ok'
    message.value = res?.message || 'Your email has been verified. Welcome to Veyra Online!'
  } catch (err: any) {
    status.value = 'err'
    message.value = err.message || 'The verification link is invalid or has expired.'
  }
})
</script>

<style scoped>
.auth-page { padding: 80px 20px; display: flex; justify-content: center; }
.auth-card { width: 100%; max-width: 460px; padding: 42px 30px; }
</style>
