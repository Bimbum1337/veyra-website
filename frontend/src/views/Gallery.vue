<template>
  <div class="page-section container">
    <div class="page-header">
      <div class="page-eyebrow"><ImageIcon :size="13" /> Visual Archives</div>
      <h1 class="page-title">Artwork Gallery</h1>
      <p class="page-subtitle">Explore all 8 bespoke Veyra Online high-resolution loading artworks across Alexandria, Baghdad, Jupiter, and beyond.</p>
    </div>

    <div class="gallery-grid">
      <div v-for="(art, i) in artworks" :key="art.src" class="panel-ornate art-card" @click="activeIdx = i">
        <img :src="art.src" :alt="art.title" />
        <div class="art-overlay">
          <div class="font-display text-gold">{{ art.title }}</div>
          <span>{{ art.sub }}</span>
        </div>
      </div>
    </div>

    <Teleport to="body">
      <div v-if="activeIdx !== null" class="modal-backdrop" @click.self="activeIdx = null">
        <div class="lightbox">
          <img :src="artworks[activeIdx].src" :alt="artworks[activeIdx].title" />
          <div class="lb-bar">
            <div>
              <strong class="font-display text-gold">{{ artworks[activeIdx].title }}</strong>
              <span style="margin-left: 10px; font-size: 12.5px; color: var(--text-muted)">{{ artworks[activeIdx].sub }}</span>
            </div>
            <div style="display: flex; gap: 8px">
              <button class="btn btn-obsidian btn-sm" @click="prev">Prev</button>
              <button class="btn btn-obsidian btn-sm" @click="next">Next</button>
              <button class="btn btn-gold btn-sm" @click="activeIdx = null">Close</button>
            </div>
          </div>
        </div>
      </div>
    </Teleport>
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue'
import { Image as ImageIcon } from 'lucide-vue-next'

const artworks = [
  { src: '/assets/veyra/veyra_loading_alexandria.png', title: 'Alexandria Arcane', sub: 'City of Mirrors & Ancient Secrets' },
  { src: '/assets/veyra/veyra_loading_baghdad.png', title: 'Baghdad Imperial Citadel', sub: 'Grand Bazaar & Royal Dome' },
  { src: '/assets/veyra/veyra_loading_china.png', title: 'Eastern Dynasty', sub: 'Jangan Gates & Golden Dragons' },
  { src: '/assets/veyra/veyra_loading_europe.png', title: 'Constantinople Bastion', sub: 'Western Cathedrals & Knights' },
  { src: '/assets/veyra/veyra_loading_arena.png', title: 'Imperial Battle Arena', sub: 'PvP Tournament Colosseum' },
  { src: '/assets/veyra/veyra_loading_clash.png', title: 'Caravan Clash', sub: 'Hunter vs Thief Desert Ambush' },
  { src: '/assets/veyra/veyra_loading_jupiter.png', title: 'Jupiter Temple', sub: 'Sanctum of Mythic Gods' },
  { src: '/assets/veyra/veyra_loading_phantom.png', title: 'Phantom Frontier', sub: 'Obsidian Rift & Fallen Legends' }
]

const activeIdx = ref<number | null>(null)
function prev() {
  if (activeIdx.value === null) return
  activeIdx.value = (activeIdx.value - 1 + artworks.length) % artworks.length
}
function next() {
  if (activeIdx.value === null) return
  activeIdx.value = (activeIdx.value + 1) % artworks.length
}
</script>

<style scoped>
.gallery-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(320px, 1fr)); gap: 18px; }
.art-card { position: relative; aspect-ratio: 16 / 9; overflow: hidden; cursor: zoom-in; }
.art-card img { width: 100%; height: 100%; object-fit: cover; transition: transform 0.45s ease; }
.art-card:hover img { transform: scale(1.07); }
.art-overlay {
  position: absolute;
  inset: 0;
  background: linear-gradient(180deg, transparent 45%, rgba(6,8,14,0.94));
  display: flex;
  flex-direction: column;
  justify-content: flex-end;
  padding: 16px;
}
.art-overlay span { font-size: 12px; color: var(--text-secondary); }

.lightbox {
  max-width: min(1100px, 94vw);
  border-radius: 12px;
  overflow: hidden;
  border: 1px solid var(--border-gold);
  background: #06080e;
}
.lightbox img { max-height: 75vh; width: 100%; object-fit: contain; background: #000; }
.lb-bar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 14px 18px;
  flex-wrap: wrap;
  gap: 10px;
}
</style>
