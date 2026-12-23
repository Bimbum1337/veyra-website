<template>
  <footer class="site-footer">
    <div class="footer-glow"></div>
    <div class="container footer-grid">
      <div class="footer-brand">
        <div class="fb-top">
          <img src="/assets/veyra/veyra_icon_emblem.jpg" alt="Veyra" class="fb-emblem" />
          <img src="/assets/veyra/veyra_logo_text_512w.png" alt="Veyra Online" class="fb-logo" />
        </div>
        <p class="fb-desc">
          {{ t('veyra.footer.desc') }}
        </p>
        <div class="fb-tags">
          <span class="badge badge-gold">Cap 130</span>
          <span class="badge badge-cyan">CH / EU</span>
          <span class="badge badge-violet">play-veyra.online</span>
        </div>
      </div>

      <div class="footer-col">
        <h4>{{ t('veyra.footer.realm') }}</h4>
        <router-link to="/ranking">{{ t('veyra.footer.hallOfFame') }}</router-link>
        <router-link to="/uniques">{{ t('veyra.nav.uniques') }}</router-link>
        <router-link to="/news">{{ t('veyra.footer.newsUpdates') }}</router-link>
        <router-link to="/features">{{ t('veyra.nav.features') }}</router-link>
      </div>

      <div class="footer-col">
        <h4>{{ t('veyra.footer.toolsPortal') }}</h4>
        <router-link to="/alchemy">{{ t('veyra.nav.alchemy') }}</router-link>
        <router-link to="/compare">{{ t('veyra.nav.compare') }}</router-link>
        <router-link to="/build-planner">{{ t('veyra.nav.buildPlanner') }}</router-link>
        <router-link to="/drop-tracker">{{ t('veyra.nav.dropTracker') }}</router-link>
        <router-link to="/download">{{ t('veyra.nav.download') }}</router-link>
      </div>

      <div class="footer-col">
        <h4>{{ t('veyra.footer.legalSupport') }}</h4>
        <router-link to="/privacy">{{ t('veyra.footer.privacy') }}</router-link>
        <router-link to="/terms">{{ t('veyra.footer.terms') }}</router-link>
        <router-link to="/refund">{{ t('veyra.footer.refund') }}</router-link>
        <a :href="site.discordUrl" target="_blank" rel="noopener">{{ t('veyra.footer.discord') }}</a>
      </div>
    </div>

    <div class="footer-partners">
      <div class="container fp-inner">
        <span class="fp-label">Community Partners</span>
        <div class="fp-links">
          <a href="https://www.elitepvpers.com/" target="_blank" rel="noopener" class="fp-badge fp-epvp" title="elitepvpers">
            <img src="/assets/images/backlinks/elitepvpers.png" alt="elitepvpers" />
          </a>
          <a href="https://srocave.com/" target="_blank" rel="noopener" class="fp-badge fp-srocave" title="SroCave">
            <img src="/assets/images/backlinks/srocave.png" alt="SroCave" />
          </a>
          <a href="https://srotr.com/" target="_blank" rel="noopener" class="fp-badge fp-srotr" title="SroTR">
            <img src="/assets/images/backlinks/srotr.png" alt="SroTR" />
          </a>
        </div>
      </div>
    </div>

    <div class="footer-bottom">
      <div class="container fb-bottom-inner">
        <span>© {{ new Date().getFullYear() }} Veyra Online (play-veyra.online). All rights reserved.</span>
        <span class="fb-note">{{ t('veyra.footer.tagline') }}</span>
      </div>
    </div>
  </footer>
</template>

<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useSiteStore } from '@/stores/site'
const { t } = useI18n()
const site = useSiteStore()
</script>

<style scoped>
.site-footer {
  position: relative;
  z-index: 2;
  margin-top: 60px;
  background: linear-gradient(180deg, rgba(6, 8, 14, 0.72), #04060b);
  border-top: 1px solid rgba(217, 164, 65, 0.24);
  overflow: hidden;
}
.footer-glow {
  position: absolute;
  top: -80px;
  left: 50%;
  transform: translateX(-50%);
  width: 680px;
  height: 140px;
  background: radial-gradient(ellipse, rgba(217, 164, 65, 0.16), transparent 70%);
  pointer-events: none;
}
.footer-grid {
  display: grid;
  grid-template-columns: 1.8fr 1fr 1fr 1fr;
  gap: 36px;
  padding: 50px 22px 42px;
}
.fb-top {
  display: flex;
  align-items: center;
  gap: 12px;
  margin-bottom: 14px;
}
.fb-emblem {
  width: 44px;
  height: 44px;
  border-radius: 10px;
  border: 1px solid var(--border-gold);
}
.fb-logo { height: 34px; width: auto; }
.fb-desc {
  color: var(--text-secondary);
  font-size: 13.5px;
  max-width: 380px;
  margin: 0 0 16px;
}
.fb-tags { display: flex; flex-wrap: wrap; gap: 7px; }

.footer-col h4 {
  font-family: var(--font-display);
  font-size: 12px;
  letter-spacing: 0.14em;
  text-transform: uppercase;
  color: var(--gold-200);
  margin: 0 0 14px;
}
.footer-col a {
  display: block;
  color: var(--text-secondary);
  font-size: 13.5px;
  margin-bottom: 9px;
  transition: color 0.18s ease, transform 0.18s ease;
}
.footer-col a:hover {
  color: var(--gold-200);
  transform: translateX(3px);
}

.footer-partners {
  border-top: 1px solid rgba(255, 255, 255, 0.06);
  padding: 18px 0;
  background: rgba(0, 0, 0, 0.22);
}
.fp-inner {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 16px;
}
.fp-label {
  font-family: var(--font-display);
  font-size: 11px;
  letter-spacing: 0.16em;
  text-transform: uppercase;
  color: var(--text-muted);
}
.fp-links {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 14px;
}
.fp-badge {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  height: 44px;
  padding: 6px 14px;
  border-radius: 8px;
  background: rgba(8, 10, 16, 0.85);
  border: 1px solid rgba(217, 164, 65, 0.25);
  transition: transform 0.18s ease, border-color 0.18s ease, box-shadow 0.18s ease;
}
.fp-badge:hover {
  transform: translateY(-2px);
  border-color: rgba(217, 164, 65, 0.72);
  box-shadow: 0 6px 18px rgba(217, 164, 65, 0.16);
}
.fp-badge img {
  height: 30px;
  width: auto;
  object-fit: contain;
  display: block;
}
.fp-srocave,
.fp-srotr {
  background: #000;
}
.fp-srocave img,
.fp-srotr img {
  mix-blend-mode: lighten;
}

.footer-bottom {
  border-top: 1px solid rgba(255, 255, 255, 0.06);
  padding: 16px 0;
  font-size: 12.5px;
  color: var(--text-muted);
}
.fb-bottom-inner {
  display: flex;
  justify-content: space-between;
  align-items: center;
  flex-wrap: wrap;
  gap: 10px;
}
@media (max-width: 900px) {
  .footer-grid { grid-template-columns: 1fr 1fr; }
}
@media (max-width: 560px) {
  .footer-grid { grid-template-columns: 1fr; }
}
</style>
