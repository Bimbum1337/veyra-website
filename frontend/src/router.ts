import { createRouter, createWebHistory, RouteRecordRaw } from 'vue-router'
import MainLayout from '@/layouts/MainLayout.vue'

const routes: RouteRecordRaw[] = [
  {
    path: '/teaser',
    name: 'Teaser',
    component: () => import('@/views/Teaser.vue'),
    meta: { title: 'Launching Soon' }
  },
  {
    path: '/',
    component: MainLayout,
    children: [
      { path: '', name: 'Home', component: () => import('@/views/Home.vue'), meta: { title: 'Cap 130 Silkroad MMO' } },
      { path: 'ranking', name: 'Ranking', component: () => import('@/views/Ranking.vue'), meta: { title: 'Hall of Fame' } },
      { path: 'ranking/player/:name', name: 'PlayerDetail', component: () => import('@/views/PlayerDetail.vue'), meta: { title: 'Character Profile' } },
      { path: 'ranking/guild/:name', name: 'GuildDetail', component: () => import('@/views/GuildDetail.vue'), meta: { title: 'Guild Hall' } },
      { path: 'ranking/union/:id', name: 'UnionDetail', component: () => import('@/views/UnionDetail.vue'), meta: { title: 'Union Alliance' } },
      { path: 'grand-bazaar', redirect: '/' },
      { path: 'drop-tracker', name: 'DropTracker', component: () => import('@/views/DropTracker.vue'), meta: { title: 'Drop Tracker' } },
      { path: 'uniques', name: 'UniquesBoard', component: () => import('@/views/UniquesBoard.vue'), meta: { title: 'Unique Tracker' } },
      { path: 'alchemy', name: 'AlchemyLab', component: () => import('@/views/AlchemyLab.vue'), meta: { title: 'Alchemy Lab & Simulator' } },
      { path: 'compare', name: 'PlayerCompare', component: () => import('@/views/PlayerCompare.vue'), meta: { title: 'Compare Warriors' } },
      { path: 'live-feed', redirect: '/' },
      { path: 'build-planner', name: 'BuildPlanner', component: () => import('@/views/BuildPlanner.vue'), meta: { title: 'Build & Mastery Planner' } },
      { path: 'tournament', redirect: '/' },
      { path: 'download', name: 'Download', component: () => import('@/views/Download.vue'), meta: { title: 'Download Client' } },
      { path: 'news', name: 'News', component: () => import('@/views/News.vue'), meta: { title: 'News & Updates' } },
      { path: 'p/:slug', name: 'PageView', component: () => import('@/views/PageView.vue'), meta: { title: 'Information' } },
      { path: 'features', name: 'Features', component: () => import('@/views/Features.vue'), meta: { title: 'Game Features' } },
      { path: 'gallery', redirect: '/' },
      { path: 'privacy', name: 'PrivacyPolicy', component: () => import('@/views/legal/PrivacyPolicy.vue'), meta: { title: 'Privacy Policy' } },
      { path: 'terms', name: 'TermsOfService', component: () => import('@/views/legal/TermsOfService.vue'), meta: { title: 'Terms of Service' } },
      { path: 'refund', name: 'RefundPolicy', component: () => import('@/views/legal/RefundPolicy.vue'), meta: { title: 'Refund Policy' } },
      { path: 'login', name: 'Login', component: () => import('@/views/Login.vue'), meta: { title: 'Sign In', guestOnly: true } },
      { path: 'register', name: 'Register', component: () => import('@/views/Register.vue'), meta: { title: 'Create Account', guestOnly: true } },
      { path: 'verify-email', name: 'VerifyEmail', component: () => import('@/views/VerifyEmail.vue'), meta: { title: 'Verify Email' } },
      { path: 'forgot-password', name: 'ForgotPassword', component: () => import('@/views/ForgotPassword.vue'), meta: { title: 'Forgot Password' } },
      { path: 'reset-password', name: 'ResetPassword', component: () => import('@/views/ResetPassword.vue'), meta: { title: 'Reset Password' } },
      {
        path: 'dashboard',
        name: 'UserDashboard',
        component: () => import('@/views/user/Dashboard.vue'),
        meta: { title: 'Dashboard', requiresAuth: true }
      },
      { path: ':pathMatch(.*)*', name: 'NotFound', component: () => import('@/views/NotFound.vue'), meta: { title: '404 Not Found' } }
    ]
  },
  {
    path: '/reseller',
    component: () => import('@/layouts/ResellerLayout.vue'),
    meta: { requiresAuth: true, requiresReseller: true },
    children: [
      { path: '', redirect: '/reseller/dashboard' },
      { path: 'dashboard', name: 'ResellerDashboard', component: () => import('@/views/reseller/Dashboard.vue'), meta: { title: 'Reseller Dashboard' } }
    ]
  },
  {
    path: '/admin',
    component: () => import('@/layouts/AdminLayout.vue'),
    meta: { requiresAuth: true, requiresAdmin: true },
    children: [
      { path: '', redirect: '/admin/dashboard' },
      { path: 'dashboard', name: 'AdminDashboard', component: () => import('@/views/admin/Dashboard.vue'), meta: { title: 'Admin Dashboard' } },
      { path: 'news', name: 'AdminNews', component: () => import('@/views/admin/NewsManager.vue'), meta: { title: 'News Manager' } },
      { path: 'downloads', name: 'AdminDownloads', component: () => import('@/views/admin/DownloadsManager.vue'), meta: { title: 'Downloads Manager' } },
      { path: 'pages', name: 'AdminPages', component: () => import('@/views/admin/PagesManager.vue'), meta: { title: 'CMS Pages' } },
      { path: 'settings', name: 'AdminSettings', component: () => import('@/views/admin/SettingsManager.vue'), meta: { title: 'Site Settings' } },
      { path: 'ranking-tabs', name: 'AdminRankingTabs', component: () => import('@/views/admin/RankingTabsManager.vue'), meta: { title: 'Ranking Tabs' } },
      { path: 'streams', name: 'AdminStreams', component: () => import('@/views/admin/StreamsManager.vue'), meta: { title: 'Streams Manager' } },
      { path: 'donations', name: 'AdminDonations', component: () => import('@/views/admin/DonationsManager.vue'), meta: { title: 'Donations Manager' } },
      { path: 'game-features/players', name: 'AdminPlayers', component: () => import('@/views/admin/PlayersList.vue'), meta: { title: 'Players Directory' } },
      { path: 'game-features/players/:id', name: 'AdminPlayerInspector', component: () => import('@/views/admin/PlayerInspector.vue'), meta: { title: 'GM Player Inspector' } }
    ]
  }
]

const router = createRouter({
  history: createWebHistory(),
  routes,
  scrollBehavior(_to, _from, saved) {
    return saved || { top: 0, behavior: 'smooth' }
  }
})

router.beforeEach((to) => {
  const siteName = window.APP_CONFIG?.SITE_NAME || 'Veyra Online'
  document.title = to.meta.title ? `${to.meta.title} — ${siteName}` : siteName

  const token = localStorage.getItem('Veyra-Token') || localStorage.getItem('User-Token')
  const isAdmin = localStorage.getItem('IsAdmin') === 'true'
  const isReseller = localStorage.getItem('IsReseller') === 'true'

  if (to.matched.some((r) => r.meta.requiresAdmin)) {
    if (!token || !isAdmin) return { path: '/login', query: { redirect: to.fullPath } }
  } else if (to.matched.some((r) => r.meta.requiresReseller)) {
    if (!token || (!isReseller && !isAdmin)) return { path: '/login', query: { redirect: to.fullPath } }
  } else if (to.matched.some((r) => r.meta.requiresAuth)) {
    if (!token) return { path: '/login', query: { redirect: to.fullPath } }
  } else if (to.meta.guestOnly && token) {
    return '/dashboard'
  }
  return true
})

export default router
