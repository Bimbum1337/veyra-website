<template>
  <div class="page-section container">
    <div class="page-header">
      <div class="page-eyebrow"><Sparkles :size="13" /> {{ t('veyra.features.eyebrow') }}</div>
      <h1 class="page-title">{{ t('veyra.features.title') }}</h1>
      <p class="page-subtitle">{{ t('veyra.features.subtitle') }}</p>
    </div>

    <div class="feature-list">
      <section v-for="(f, i) in features" :key="i" class="panel-ornate feat-card" :class="{ reverse: i % 2 === 1 }">
        <div class="feat-media">
          <img :src="f.img" :alt="f.title" />
          <span class="badge badge-gold feat-tag">{{ f.tag }}</span>
        </div>
        <div class="feat-body">
          <h2 class="font-display text-gradient-gold">{{ f.title }}</h2>
          <p>{{ f.desc }}</p>
          <ul>
            <li v-for="(pt, j) in f.points" :key="j"><Check :size="14" class="text-gold" /> {{ pt }}</li>
          </ul>
        </div>
      </section>
    </div>
  </div>
</template>

<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { Check, Sparkles } from 'lucide-vue-next'
const { t } = useI18n()

const features = [
  {
    tag: 'Beta Phase',
    title: 'Fair Open Beta & Balanced Progression',
    img: '/assets/veyra/veyra_loading_alexandria.png',
    desc: 'Test builds, report feedback, and compete for launch rewards in a carefully tuned Cap 130 realm honoring classic Silkroad identity.',
    points: ['Chinese & European 260 Mastery Caps', 'Active GM events & transparent drop tables', 'Anti-bot hardware limits & fair economy']
  },
  {
    tag: 'Job Warfare',
    title: 'Hunter vs Thief Triangle Conflict',
    img: '/assets/veyra/veyra_loading_clash.png',
    desc: 'High-stakes caravan runs between Jangan, Donwhang, Hotan, and Alexandria fuel the entire realm economy with constant open-world tension.',
    points: ['Live server-wide Hunter vs Thief balance tracking', 'Dedicated Job Gear paperdoll slots & ranking tabs', 'Exclusive Silk & gold rewards for top job heroes']
  },
  {
    tag: 'Alchemy',
    title: 'Rewarding Alchemy & Mythic SOX Tiers',
    img: '/assets/veyra/veyra_loading_jupiter.png',
    desc: 'Every plus, stone, and Advanced Elixir carries thrilling weight. Hunt Star, Moon, Nova, and Egyptian tiers across high-level dungeons.',
    points: ['Live SOX Drop feed on the home portal', 'Visual Item Points power score on every character', 'Balanced lucky powder & elixir economy']
  },
  {
    tag: 'Sovereignty',
    title: 'Fortress War & Guild Sovereignty',
    img: '/assets/veyra/veyra_loading_china.png',
    desc: 'Rally your guild to conquer Jangan, Hotan, and Bandit fortresses and command realm taxation.',
    points: ['Live sovereignty banners & guild crests', 'Dedicated Guild profile halls & live member rosters', 'Weekly scheduled Fortress War battles']
  },
  {
    tag: 'Next-Gen',
    title: 'Dual Client — Classic & UE 5.8 Visuals',
    img: '/assets/veyra/veyra_loading_europe.png',
    desc: 'Play with timeless classic Silkroad performance or experience our modern Unreal Engine 5.8 client with PBR materials and cinematic lighting.',
    points: ['100% shared realm & live character progression', 'Modern UI, smooth camera, and high-FPS rendering', 'Zero gameplay advantage — pure visual immersion']
  }
]
</script>

<style scoped>
.feature-list { display: flex; flex-direction: column; gap: 24px; }
.feat-card {
  display: grid;
  grid-template-columns: 1.05fr 1fr;
  overflow: hidden;
  align-items: stretch;
}
.feat-card.reverse .feat-media { order: 2; }
.feat-media { position: relative; min-height: 290px; }
.feat-media img { width: 100%; height: 100%; object-fit: cover; }
.feat-tag { position: absolute; top: 14px; left: 14px; }
.feat-body { padding: 34px; display: flex; flex-direction: column; justify-content: center; }
.feat-body h2 { margin: 0 0 12px; font-size: 25px; }
.feat-body p { color: var(--text-secondary); margin: 0 0 18px; font-size: 14.5px; }
.feat-body ul { list-style: none; padding: 0; margin: 0; display: flex; flex-direction: column; gap: 9px; }
.feat-body li { display: flex; align-items: center; gap: 9px; font-size: 13.5px; color: #f4f1ea; }
@media (max-width: 860px) {
  .feat-card { grid-template-columns: 1fr; }
  .feat-card.reverse .feat-media { order: 0; }
}
</style>
