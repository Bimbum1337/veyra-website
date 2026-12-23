<template>
  <Teleport to="body">
    <div class="toast-stack" aria-live="polite">
      <TransitionGroup name="toast">
        <div
          v-for="t in site.toasts"
          :key="t.id"
          class="toast-item"
          :class="'t-' + t.type"
          @click="site.dismissToast(t.id)"
        >
          <div class="t-icon">
            <CheckCircle2 v-if="t.type === 'success'" :size="18" />
            <AlertTriangle v-else-if="t.type === 'warning'" :size="18" />
            <XCircle v-else-if="t.type === 'error'" :size="18" />
            <Info v-else :size="18" />
          </div>
          <div class="t-body">
            <div v-if="t.title" class="t-title">{{ t.title }}</div>
            <div class="t-msg">{{ t.message }}</div>
          </div>
        </div>
      </TransitionGroup>
    </div>
  </Teleport>
</template>

<script setup lang="ts">
import { AlertTriangle, CheckCircle2, Info, XCircle } from 'lucide-vue-next'
import { useSiteStore } from '@/stores/site'
const site = useSiteStore()
</script>

<style scoped>
.toast-stack {
  position: fixed;
  top: 88px;
  right: 20px;
  z-index: 4000;
  display: flex;
  flex-direction: column;
  gap: 10px;
  max-width: 360px;
  width: calc(100vw - 40px);
}
.toast-item {
  display: flex;
  gap: 11px;
  align-items: flex-start;
  padding: 13px 15px;
  border-radius: 10px;
  background: rgba(11, 15, 26, 0.96);
  border: 1px solid rgba(255, 255, 255, 0.14);
  box-shadow: 0 18px 40px rgba(0, 0, 0, 0.65);
  cursor: pointer;
}
.t-success { border-color: rgba(16, 185, 129, 0.5); }
.t-success .t-icon { color: #34d399; }
.t-error { border-color: rgba(239, 68, 68, 0.55); }
.t-error .t-icon { color: #f87171; }
.t-warning { border-color: rgba(245, 158, 11, 0.55); }
.t-warning .t-icon { color: #fbbf24; }
.t-info { border-color: rgba(217, 164, 65, 0.5); }
.t-info .t-icon { color: var(--gold-200); }
.t-title { font-weight: 700; font-size: 13px; margin-bottom: 2px; color: #fff; }
.t-msg { font-size: 13px; color: var(--text-secondary); line-height: 1.4; }

.toast-enter-active, .toast-leave-active { transition: all 0.25s ease; }
.toast-enter-from, .toast-leave-to { opacity: 0; transform: translateX(24px); }
</style>
