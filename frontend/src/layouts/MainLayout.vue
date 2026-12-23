<template>
  <div class="main-shell">
    <div class="ambient-glow" aria-hidden="true"></div>
    <Navbar />
    <main class="main-content">
      <router-view v-slot="{ Component }">
        <Transition name="fade" mode="out-in">
          <component :is="Component" />
        </Transition>
      </router-view>
    </main>
    <Footer />
  </div>
</template>

<script setup lang="ts">
import Navbar from '@/components/Navbar.vue'
import Footer from '@/components/Footer.vue'
</script>

<style scoped>
.main-shell {
  min-height: 100vh;
  display: flex;
  flex-direction: column;
  position: relative;
}
.ambient-glow {
  position: fixed;
  inset: 0;
  pointer-events: none;
  z-index: 0;
  background:
    radial-gradient(circle at 20% 18%, rgba(217, 164, 65, 0.08), transparent 45%),
    radial-gradient(circle at 82% 24%, rgba(76, 201, 240, 0.06), transparent 40%);
}
.main-content {
  flex: 1;
  position: relative;
  z-index: 2;
}
</style>
