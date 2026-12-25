<template>
  <div class="page-section container">
    <div class="page-header">
      <div class="page-eyebrow"><Download :size="13" /> {{ t('veyra.download.eyebrow') }}</div>
      <h1 class="page-title">{{ t('veyra.download.title') }}</h1>
      <p class="page-subtitle">{{ t('veyra.download.subtitle') }}</p>
    </div>

    <!-- Featured Android Mobile APK (Always Latest) -->
    <div id="mobile" class="panel-ornate mobile-apk-card" style="margin-bottom: 24px">
      <div class="mobile-apk-main">
        <div class="mobile-apk-icon">
          <Smartphone :size="30" class="text-gold" />
        </div>
        <div class="mobile-apk-info">
          <h2 class="font-display">Veyra Online Mobile (Android APK)</h2>
          <p class="m-desc">
            Native 64-bit Android edition (Vulkan / OpenGL ES 3.0). Always downloads the newest published build automatically.
          </p>
          <div class="m-meta">
            <span class="badge badge-gold">Android 7.1+ (ARM64)</span>
            <span class="badge badge-cyan">{{ mobileVersionLabel }}</span>
            <span v-if="mobileSizeLabel" class="badge badge-gold">{{ mobileSizeLabel }}</span>
            <span class="badge badge-cyan">~890 MB Auto-Patch</span>
          </div>
          <p v-if="mobileNotes" class="mobile-notes">{{ mobileNotes }}</p>
        </div>
        <div class="mobile-apk-cta">
          <a :href="mobileApkHref" download="VeyraOnline-latest.apk" class="btn btn-gold btn-lg">
            <Download :size="16" /> Download Latest APK
          </a>
        </div>
      </div>
      <div class="mobile-apk-steps">
        <span><strong>1.</strong> Download APK</span>
        <span><strong>2.</strong> Allow "Install Unknown Apps"</span>
        <span><strong>3.</strong> Open &amp; auto-download game data</span>
      </div>
    </div>

    <!-- Mirrors -->
    <div class="mirror-grid mirror-grid--single">
      <div v-for="(d, i) in clients" :key="i" class="panel-ornate mirror-card">
        <div class="mirror-icon">
          <HardDrive :size="28" class="text-gold" />
        </div>
        <div class="mirror-info">
          <h3 class="font-display">{{ pick(d, ['name', 'Name', 'title', 'Title'], 'Client Mirror') }}</h3>
          <p class="m-desc">{{ pick(d, ['description', 'Description', 'provider', 'Provider'], 'High-speed full game client') }}</p>
          <div class="m-meta">
            <span class="badge badge-gold">{{ pick(d, ['size', 'Size', 'fileSize', 'FileSize']) || formatBytes(pick(d, ['sizeBytes', 'SizeBytes'])) || 'Full Client' }}</span>
            <span v-if="pick(d, ['tags', 'Tags', 'version', 'Version'])" class="badge badge-cyan">{{ pick(d, ['tags', 'Tags']) || ('v' + pick(d, ['version', 'Version'])) }}</span>
          </div>
        </div>
        <a :href="pick(d, ['url', 'Url', 'link', 'Link'], '#')" target="_blank" rel="noopener" class="btn btn-gold mirror-cta">
          <Download :size="15" /> {{ t('veyra.download.downloadNow') }}
        </a>
      </div>
    </div>

    <!-- PC System Requirements (UE 5.8 Client) -->
    <h2 class="req-section-title font-display" style="margin-top: 30px">
      <Cpu :size="18" class="text-gold" /> PC Requirements — UE 5.8 Client (3.01 GB Installer / 3.41 GB Installed)
    </h2>
    <div class="req-grid">
      <div class="panel-ornate">
        <div class="panel-header"><h3 class="panel-title"><Cpu :size="15" /> {{ t('veyra.download.minReq') }} — Classic / Low-End</h3></div>
        <div class="panel-body req-list">
          <div><span>OS</span><strong>Windows 10 64-bit</strong></div>
          <div><span>CPU</span><strong>Intel Core i3 (4th gen+) / AMD Ryzen 3</strong></div>
          <div><span>RAM</span><strong>6 GB (8 GB recommended)</strong></div>
          <div><span>GPU</span><strong>DX11 SM5 (1–2 GB VRAM) — Intel HD/UHD 6xx, Vega 3/8, GTX 750 Ti / MX150+</strong></div>
          <div><span>Graphics API</span><strong>DirectX 11 (SM5) / DirectX 12 &bull; Auto Low-End Mode</strong></div>
          <div><span>Storage</span><strong>5 GB Free HDD/SSD (3.41 GB installed)</strong></div>
          <div class="req-fps"><span>Expected FPS</span><strong>45–60 FPS @ 1080p (DX11 cap 60 &bull; 2 FPS background freeze)</strong></div>
        </div>
      </div>
      <div class="panel-ornate">
        <div class="panel-header"><h3 class="panel-title"><Zap :size="15" /> {{ t('veyra.download.recReq') }} — High / Modern</h3></div>
        <div class="panel-body req-list">
          <div><span>OS</span><strong>Windows 10 / 11 64-bit</strong></div>
          <div><span>CPU</span><strong>Intel Core i5 (8th gen+) / AMD Ryzen 5 (6-core)</strong></div>
          <div><span>RAM</span><strong>8–16 GB (16 GB for multi-client / Modern Lumen)</strong></div>
          <div><span>GPU</span><strong>DX12 SM6 (4–6 GB+ VRAM) — GTX 1660 / RTX 2060 / RX 5600 XT+ (RTX 3060+ for Lumen)</strong></div>
          <div><span>Graphics API</span><strong>DirectX 12 (SM6) &bull; TSR / NVIDIA DLSS</strong></div>
          <div><span>Storage</span><strong>6 GB Free SSD (3.41 GB installed + cache)</strong></div>
          <div class="req-fps"><span>Expected FPS</span><strong>100–120+ FPS Classic (up to 500) &bull; 60–100+ FPS Modern Lumen @ 1080p</strong></div>
        </div>
      </div>
    </div>

    <!-- Android Mobile Requirements -->
    <h2 class="req-section-title font-display" style="margin-top: 26px">
      <Smartphone :size="18" class="text-gold" /> Android Mobile Requirements (50.8 MB APK + ~890 MB Auto-Patch)
    </h2>
    <div class="req-grid">
      <div class="panel-ornate">
        <div class="panel-header"><h3 class="panel-title"><Smartphone :size="15" /> Android Minimum (Low Tier)</h3></div>
        <div class="panel-body req-list">
          <div><span>OS</span><strong>Android 7.1+ (API 25, 64-bit ARM64)</strong></div>
          <div><span>SoC / CPU</span><strong>Snapdragon 660 / Helio G80 / Exynos 9611+</strong></div>
          <div><span>RAM</span><strong>4 GB (Auto Low-RAM MemoryGuard, 70% scale, MSAA 2x)</strong></div>
          <div><span>Graphics API</span><strong>OpenGL ES 3.0 / Vulkan</strong></div>
          <div><span>Storage</span><strong>2.5 GB Free (51 MB APK + 890 MB patch &rarr; 1.71 GB installed)</strong></div>
          <div class="req-fps"><span>Expected FPS</span><strong>30 FPS stable (Low preset; 30/60/90/120 cap in settings)</strong></div>
        </div>
      </div>
      <div class="panel-ornate">
        <div class="panel-header"><h3 class="panel-title"><Zap :size="15" /> Android Recommended (Medium / High Tier)</h3></div>
        <div class="panel-body req-list">
          <div><span>OS</span><strong>Android 11+ (64-bit ARM64)</strong></div>
          <div><span>SoC / CPU</span><strong>Snapdragon 778G / 870 / 8 Gen 1+ / Dimensity 8100+</strong></div>
          <div><span>RAM</span><strong>6–8 GB+ (6 GB Medium 85% &bull; 8 GB+ High 100% scale, MSAA 4x)</strong></div>
          <div><span>Graphics API</span><strong>Vulkan (primary) / OpenGL ES 3.0</strong></div>
          <div><span>Storage</span><strong>3 GB+ Free UFS Storage</strong></div>
          <div class="req-fps"><span>Expected FPS</span><strong>60 FPS (Medium/High) &bull; 90–120 FPS on 90/120 Hz screens</strong></div>
        </div>
      </div>
    </div>

    <!-- 6-Step Install Guide -->
    <div class="panel-ornate" style="margin-top: 30px">
      <div class="panel-header"><h3 class="panel-title"><ListChecks :size="15" /> 6-Step Installation Guide</h3></div>
      <div class="panel-body steps-grid">
        <div v-for="(s, idx) in installSteps" :key="idx" class="step-card">
          <div class="step-num font-display">0{{ idx + 1 }}</div>
          <h4>{{ s.title }}</h4>
          <p>{{ s.desc }}</p>
        </div>
      </div>
    </div>

    <!-- FAQ Accordion -->
    <div class="panel-ornate" style="margin-top: 30px">
      <div class="panel-header"><h3 class="panel-title"><HelpCircle :size="15" /> Frequently Asked Questions</h3></div>
      <div class="panel-body faq-list">
        <div v-for="(f, i) in faqs" :key="i" class="faq-item">
          <button class="faq-q" @click="openFaq = openFaq === i ? -1 : i">
            <span>{{ f.q }}</span>
            <ChevronDown :size="16" :style="{ transform: openFaq === i ? 'rotate(180deg)' : 'none', transition: '0.2s' }" />
          </button>
          <div v-show="openFaq === i" class="faq-a">{{ f.a }}</div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { ChevronDown, Cpu, Download, HardDrive, HelpCircle, ListChecks, Smartphone, Zap } from 'lucide-vue-next'
import { api } from '@/api/client'
import { extractArray, formatBytes, pick } from '@/utils/format'

const { t } = useI18n()

const mirrors = ref<any[]>([
  {
    name: 'Veyra Online Full Installer (Official CDN)',
    description: 'UE 5.8 v0.17.21 (Patch v263, auto-patching).',
    sizeBytes: 3228071578,
    tags: 'Official,Auto-Patch',
    url: 'https://play-veyra.online/downloads/VeyraSetup.exe'
  }
])

const classicClient = {
  title: 'Veyra Online Classic Client (ZIP)',
  description: 'DirectX 11, light. Unzip and start Silkroad.exe.',
  sizeBytes: 2402263096,
  tags: 'Official,Classic,Auto-Patch',
  url: 'https://play-veyra.online/downloads/VeyraClassic-0.17.24.zip'
}

const clients = computed(() => {
  const listed = mirrors.value.some((d) => String(pick(d, ['url', 'Url', 'link', 'Link'], '')).includes('/VeyraClassic'))
  return listed ? mirrors.value : [...mirrors.value, classicClient]
})

const openFaq = ref(0)

const installSteps = [
  { title: 'Register Account', desc: 'Create your free Veyra Online account and verify your email.' },
  { title: 'Download Installer', desc: 'Download VeyraSetup.exe (3.01 GB) from the Official CDN above.' },
  { title: 'Run VeyraSetup.exe', desc: 'Install to a short path like C:\\Veyra (3.41 GB disk space).' },
  { title: 'Whitelist Folder', desc: 'Add an antivirus exclusion so launcher files are never quarantined.' },
  { title: 'Run Launcher', desc: 'Open Veyra Launcher as Administrator to auto-fetch the latest engine & game patches.' },
  { title: 'Enter the Realm', desc: 'Sign in, choose China or Europe, and begin your legend!' }
]

const faqs = [
  { q: 'Is Veyra Online free to play?', a: 'Yes! All Cap 130 content, quests, Fortress Wars, and Grand Bazaar trading are 100% free to play.' },
  { q: 'Why does Windows Defender flag the launcher?', a: 'Game anti-cheat and encrypted packet hooks occasionally trigger false positives. Add your Veyra folder to exclusions.' },
  { q: 'How do I install the Classic client?', a: 'Download the ZIP and extract all of it to a short path like C:\\VeyraClassic. Close every other Silkroad launcher, open Silkroad.exe, wait for the update and press Start.' },
  { q: 'What is the difference between Classic and UE 5.8 clients?', a: 'Both connect seamlessly to the exact same realm. The UE 5.8 client unlocks modern PBR lighting, shadows, and silky framerates.' }
]

const mobileApkHref = ref('/mobile-update/android/latest.apk')
const mobileVersionLabel = ref('Latest Build')
const mobileSizeLabel = ref('')
const mobileNotes = ref('')

onMounted(async () => {
  try {
    const res = await fetch('/mobile-update/android/version.json', { cache: 'no-store' })
    if (res.ok) {
      const v = await res.json()
      if (v && v.versionCode) {
        mobileApkHref.value = `/mobile-update/android/latest.apk?v=${encodeURIComponent(String(v.versionCode))}`
      }
      if (v && v.versionName) {
        mobileVersionLabel.value = `v${v.versionName}`
      }
      const bytes = Number(v?.size ?? v?.apkSize ?? v?.sizeBytes ?? 0)
      if (bytes > 0) {
        mobileSizeLabel.value = formatBytes(bytes)
      }
      if (v && v.notes) {
        mobileNotes.value = String(v.notes)
      }
    }
  } catch {
    // keep default latest.apk link
  }
  try {
    const res = await api.downloads()
    const list = extractArray(res)
    if (list.length) mirrors.value = list
  } catch {
    // keep default cards
  }
})
</script>

<style scoped>
.mobile-apk-card { padding: 22px 24px; }
.mobile-apk-main { display: flex; align-items: center; gap: 18px; flex-wrap: wrap; }
.mobile-apk-icon {
  width: 56px;
  height: 56px;
  border-radius: 12px;
  display: flex;
  align-items: center;
  justify-content: center;
  background: rgba(217, 164, 65, 0.12);
  border: 1px solid rgba(217, 164, 65, 0.35);
  flex-shrink: 0;
}
.mobile-apk-info { flex: 1; min-width: 220px; }
.mobile-apk-info h2 { margin: 0 0 4px; font-size: 20px; color: #fff6dc; }
.mobile-apk-info .m-meta { flex-wrap: wrap; margin: 8px 0 0; }
.mobile-notes { margin: 6px 0 0; font-size: 12px; color: var(--text-muted); }
.mobile-apk-cta { flex-shrink: 0; }
.mobile-apk-steps {
  display: flex;
  flex-wrap: wrap;
  gap: 18px;
  margin-top: 16px;
  padding-top: 12px;
  border-top: 1px solid rgba(255, 255, 255, 0.06);
  font-size: 12.5px;
  color: var(--text-secondary);
}
.mobile-apk-steps strong { color: var(--gold-200); }
.mirror-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(280px, 1fr)); gap: 18px; }
.mirror-card { padding: 24px; text-align: center; display: flex; flex-direction: column; align-items: center; gap: 10px; }
.mirror-info { display: flex; flex-direction: column; align-items: center; gap: 6px; }
.mirror-card h3 { margin: 4px 0 0; color: #fff6dc; }
.mirror-cta { width: 100%; }
.mirror-grid--single { grid-template-columns: 1fr; }
.mirror-grid--single .mirror-card {
  flex-direction: row;
  flex-wrap: wrap;
  text-align: left;
  padding: 22px 24px;
  gap: 18px;
}
.mirror-grid--single .mirror-icon {
  width: 56px;
  height: 56px;
  border-radius: 12px;
  display: flex;
  align-items: center;
  justify-content: center;
  background: rgba(217, 164, 65, 0.12);
  border: 1px solid rgba(217, 164, 65, 0.35);
  flex-shrink: 0;
}
.mirror-grid--single .mirror-info { flex: 1; min-width: 220px; align-items: flex-start; gap: 4px; }
.mirror-grid--single .mirror-card h3 { margin: 0; font-size: 20px; }
.mirror-grid--single .m-meta { flex-wrap: wrap; margin: 4px 0 0; }
.mirror-grid--single .mirror-cta { width: auto; flex-shrink: 0; }
.m-desc { font-size: 13px; color: var(--text-secondary); margin: 0; }
.m-meta { display: flex; gap: 8px; margin: 4px 0 10px; }

.req-section-title {
  display: flex;
  align-items: center;
  gap: 10px;
  margin: 0 0 14px;
  font-size: 18px;
  color: #fff6dc;
  letter-spacing: 0.02em;
}
.req-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 18px; }
.req-list { display: flex; flex-direction: column; gap: 10px; }
.req-list div { display: flex; justify-content: space-between; align-items: flex-start; gap: 16px; font-size: 13.5px; border-bottom: 1px solid rgba(255,255,255,0.05); padding-bottom: 7px; }
.req-list span { color: var(--text-muted); flex-shrink: 0; }
.req-list strong { text-align: right; max-width: 68%; line-height: 1.35; }
.req-fps strong { color: var(--gold-200); }

.steps-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(230px, 1fr)); gap: 14px; }
.step-card { padding: 16px; border-radius: 9px; background: rgba(255,255,255,0.03); border: 1px solid rgba(217,164,65,0.18); }
.step-num { font-size: 22px; font-weight: 800; color: var(--gold-200); margin-bottom: 6px; }
.step-card h4 { margin: 0 0 4px; font-size: 14.5px; }
.step-card p { margin: 0; font-size: 12.5px; color: var(--text-secondary); }

.faq-item { border-bottom: 1px solid rgba(255,255,255,0.06); }
.faq-q {
  width: 100%;
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 14px 4px;
  background: transparent;
  border: 0;
  color: #f4f1ea;
  font-weight: 600;
  font-size: 14px;
  cursor: pointer;
  text-align: left;
}
.faq-a { padding: 0 4px 14px; color: var(--text-secondary); font-size: 13.5px; }
@media (max-width: 780px) { .req-grid { grid-template-columns: 1fr; } }
</style>
