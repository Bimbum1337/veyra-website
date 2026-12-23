<template>
  <div class="teaser-page">
    <ParticleCanvas :count="24" :opacity="0.55" />
    <div class="teaser-bg"></div>
    <div class="teaser-content">
      <img src="/assets/veyra/veyra_logo_text_1024w.png" alt="Veyra Online" class="t-logo" />
      <div class="page-eyebrow">Cap 130 CH / EU • Grand Opening</div>
      <h1 class="font-display text-gradient-gold t-headline">The Silk Road Awakens</h1>
      <div class="countdown-grid">
        <div class="cd-tile"><strong class="tabular">{{ parts.d }}</strong><span>Days</span></div>
        <div class="cd-tile"><strong class="tabular">{{ parts.h }}</strong><span>Hours</span></div>
        <div class="cd-tile"><strong class="tabular">{{ parts.m }}</strong><span>Minutes</span></div>
        <div class="cd-tile"><strong class="tabular">{{ parts.s }}</strong><span>Seconds</span></div>
      </div>
      <div class="t-actions">
        <router-link to="/register" class="btn btn-gold btn-lg">Pre-Register</router-link>
        <router-link to="/" class="btn btn-obsidian btn-lg">Enter Portal</router-link>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import ParticleCanvas from '@/components/ParticleCanvas.vue'
import { useSiteStore } from '@/stores/site'

const site = useSiteStore()
const targetMs = new Date('2027-01-15T18:00:00Z').getTime()

const parts = computed(() => {
  const diff = Math.max(0, Math.floor((targetMs - site.nowMs) / 1000))
  const pad = (x: number) => String(x).padStart(2, '0')
  return {
    d: pad(Math.floor(diff / 86400)),
    h: pad(Math.floor((diff % 86400) / 3600)),
    m: pad(Math.floor((diff % 3600) / 60)),
    s: pad(diff % 60)
  }
})
</script>

<style scoped>
.teaser-page {
  min-height: 100vh;
  position: relative;
  display: flex;
  align-items: center;
  justify-content: center;
  overflow: hidden;
  text-align: center;
  padding: 32px;
}
.teaser-bg {
  position: absolute;
  inset: 0;
  background:
    radial-gradient(ellipse at center, rgba(6,8,14,0.45), rgba(6,8,14,0.95)),
    url('/assets/veyra/veyra_loading_phantom.png') center/cover no-repeat;
}
.teaser-content { position: relative; z-index: 3; max-width: 780px; }
.t-logo { width: min(460px, 85vw); margin: 0 auto 18px; }
.t-headline { font-size: clamp(28px, 5vw, 52px); margin: 12px 0 30px; }
.countdown-grid { display: grid; grid-template-columns: repeat(4, 1fr); gap: 14px; margin-bottom: 34px; }
.cd-tile {
  padding: 20px 10px;
  border-radius: 12px;
  background: rgba(11, 15, 26, 0.94);
  border: 1px solid rgba(217, 164, 65, 0.4);
}
.cd-tile strong { display: block; font-family: var(--font-display); font-size: clamp(26px, 4vw, 42px); color: var(--gold-200); }
.cd-tile span { font-size: 11px; text-transform: uppercase; letter-spacing: 0.14em; color: var(--text-muted); }
.t-actions { display: flex; justify-content: center; gap: 12px; flex-wrap: wrap; }
@media (max-width: 560px) { .countdown-grid { grid-template-columns: repeat(2, 1fr); } }
</style>
