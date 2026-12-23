<template>
  <Teleport to="body">
    <Transition name="fade">
      <div v-if="site.confirmState.open" class="modal-backdrop" @click.self="site.resolveConfirm(false)">
        <div class="modal-card confirm-box">
          <div class="panel-header">
            <h3 class="panel-title">{{ site.confirmState.title }}</h3>
          </div>
          <div class="panel-body">
            <p class="confirm-msg">{{ site.confirmState.message }}</p>
            <div class="confirm-actions">
              <button class="btn btn-obsidian" @click="site.resolveConfirm(false)">
                {{ site.confirmState.cancelText }}
              </button>
              <button
                class="btn"
                :class="site.confirmState.danger ? 'btn-danger' : 'btn-gold'"
                @click="site.resolveConfirm(true)"
              >
                {{ site.confirmState.confirmText }}
              </button>
            </div>
          </div>
        </div>
      </div>
    </Transition>
  </Teleport>
</template>

<script setup lang="ts">
import { useSiteStore } from '@/stores/site'
const site = useSiteStore()
</script>

<style scoped>
.confirm-box { max-width: 440px; }
.confirm-msg { color: var(--text-secondary); font-size: 14px; margin: 0 0 22px; }
.confirm-actions { display: flex; justify-content: flex-end; gap: 10px; }
</style>
