<template>
  <router-view />
  <ToastContainer />
  <ConfirmModal />
  <CommandPalette />
</template>

<script setup lang="ts">
import { onBeforeUnmount, onMounted } from 'vue'
import ToastContainer from '@/components/ToastContainer.vue'
import ConfirmModal from '@/components/ConfirmModal.vue'
import CommandPalette from '@/components/CommandPalette.vue'
import { useAuthStore } from '@/stores/auth'
import { useSiteStore } from '@/stores/site'

const auth = useAuthStore()
const site = useSiteStore()

onMounted(() => {
  auth.init()
  site.startClock()
  site.loadHome()
  site.loadPages()
})

onBeforeUnmount(() => {
  site.stopClock()
})
</script>
