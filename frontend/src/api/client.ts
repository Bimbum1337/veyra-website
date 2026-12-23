import axios, { AxiosInstance, AxiosRequestConfig } from 'axios'

function resolveBaseUrl(): string {
  const raw = window.APP_CONFIG?.API_URL ?? '/'
  if (!raw || raw === '/') return ''
  return raw.endsWith('/') ? raw.slice(0, -1) : raw
}

export const http: AxiosInstance = axios.create({
  baseURL: resolveBaseUrl(),
  timeout: 15000,
  headers: {
    'Content-Type': 'application/json'
  }
})

http.interceptors.request.use((config) => {
  const token = localStorage.getItem('Veyra-Token') || localStorage.getItem('User-Token')
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
    config.headers['Admin-Token'] = token
  }
  return config
})

export interface ApiEnvelope<T = any> {
  code?: number
  message?: string
  data?: T
  total?: number
  [key: string]: any
}

let unauthorizedHandler: (() => void) | null = null
export function setUnauthorizedHandler(fn: () => void) {
  unauthorizedHandler = fn
}

http.interceptors.response.use(
  (response) => {
    const payload = response.data
    if (payload && typeof payload === 'object') {
      if ('success' in payload && payload.success === false) {
        const err: any = new Error(payload.error || payload.message || 'Request failed')
        err.status = response.status
        err.payload = payload
        return Promise.reject(err)
      }
      if ('code' in payload) {
        const code = Number(payload.code)
        if (code !== 200 && code !== 20000 && code !== 0) {
          if (code === 401 && unauthorizedHandler) unauthorizedHandler()
          const err: any = new Error(payload.message || 'Request failed')
          err.status = code
          err.code = code
          err.payload = payload
          return Promise.reject(err)
        }
      }
    }
    return response
  },
  (error) => {
    const status = error.response?.status
    const data = error.response?.data
    let msg = data?.message || data?.Message || data?.error || error.message || 'Network error'
    if (status === 401) {
      if (unauthorizedHandler) unauthorizedHandler()
      msg = data?.message || 'Your session has expired. Please sign in again.'
    } else if (status === 403) {
      msg = data?.message || 'You do not have permission to perform this action.'
    } else if (status === 429) {
      msg = data?.message || 'Too many requests. Please slow down and try again shortly.'
    }
    const err: any = new Error(msg)
    err.status = status
    err.code = data?.code
    err.payload = data
    return Promise.reject(err)
  }
)

export async function apiGet<T = any>(url: string, config?: AxiosRequestConfig): Promise<T> {
  const res = await http.get(url, config)
  return res.data as T
}

export async function apiPost<T = any>(url: string, body?: any, config?: AxiosRequestConfig): Promise<T> {
  const res = await http.post(url, body, config)
  return res.data as T
}

export async function apiPut<T = any>(url: string, body?: any, config?: AxiosRequestConfig): Promise<T> {
  const res = await http.put(url, body, config)
  return res.data as T
}

export async function apiDelete<T = any>(url: string, config?: AxiosRequestConfig): Promise<T> {
  const res = await http.delete(url, config)
  return res.data as T
}

/**
 * Fetch live CAPTCHA image + X-Captcha-ID header.
 */
export async function fetchCaptcha(): Promise<{ id: string; imageUrl: string }> {
  const res = await http.get('/web/api/captcha', {
    responseType: 'blob',
    params: { t: Date.now() }
  })
  const id = String(res.headers['x-captcha-id'] || res.headers['X-Captcha-ID'] || '')
  const imageUrl = URL.createObjectURL(res.data)
  return { id, imageUrl }
}

/**
 * Complete typed endpoint wrappers matching our .NET 10 /web/api/* contract.
 */
export const api = {
  // Public home & feeds
  home: () => apiGet('/web/api/home'),
  eventSchedule: () => apiGet('/web/api/event-schedule'),
  uniqueHistory: (params?: any) => apiGet('/web/api/unique-history', { params }),
  soxLog: (params?: any) => apiGet('/web/api/sox-log', { params }),
  pvpLog: (params?: any) => apiGet('/web/api/pvp-log', { params }),
  jobLog: (params?: any) => apiGet('/web/api/job-log', { params }),
  globalHistory: (params?: any) => apiGet('/web/api/global-history', { params }),
  streams: () => apiGet('/web/api/streams'),
  pages: () => apiGet('/web/api/pages'),
  pageBySlug: (slug: string) => apiGet(`/web/api/pages/${encodeURIComponent(slug)}`),
  downloads: () => apiGet('/web/api/download'),
  news: (params?: any) => apiGet('/web/api/news', { params }),
  newsCategories: () => apiGet('/web/api/news/categories'),

  // Rankings & Detail
  rankingTabs: () => apiGet('/web/api/ranking/tabs'),
  ranking: (params?: any) => apiGet('/web/api/ranking', { params }),
  playerDetail: (name: string) => apiGet('/web/api/ranking/player', { params: { name } }),
  comparePlayers: (left: string, right: string) => apiGet('/web/api/ranking/compare', { params: { left, right } }),
  guildDetail: (name: string) => apiGet('/web/api/guild/detail', { params: { name } }),
  unionDetail: (id: string | number) => apiGet('/web/api/union/detail', { params: { id } }),

  // Phase 2: Uniques Board, Alchemy Rates & Quick Search
  uniquesBoard: () => apiGet('/web/api/uniques/board'),
  alchemyRates: () => apiGet('/web/api/alchemy/rates'),
  quickSearch: (q: string) => apiGet('/web/api/search/quick', { params: { q } }),

  // Grand Bazaar / Consignment
  bazaarList: (params?: any) => apiGet('/web/api/consignment/list', { params }),

  // Drop Tracker
  dropSearch: (params?: any) => apiGet('/web/api/drop/search', { params }),
  dropMobs: (params?: any) => apiGet('/web/api/drop/mobs', { params }),

  // Tournament
  pvpTournament: () => apiGet('/web/api/pvp/tournament'),
  pvpTournamentDetail: (id: string | number) => apiGet('/web/api/pvp/tournament-detail', { params: { id } }),
  pvpLeaderboard: (params?: any) => apiGet('/web/api/pvp/leaderboard', { params }),
  pvpHistory: (params?: any) => apiGet('/web/api/pvp/history', { params }),

  // Auth
  login: (data: any) => apiPost('/web/api/login', data),
  register: (data: any) => apiPost('/web/api/register', data),
  logout: () => apiPost('/web/api/logout'),
  verifyEmail: (token: string) => apiPost('/web/api/account/verify-email', { Token: token, token }),
  resendVerification: (data: any) => apiPost('/web/api/account/resend-verification', data),
  forgotPassword: (data: any) => apiPost('/web/api/account/forgot-password', data),
  resetPassword: (data: any) => apiPost('/web/api/account/reset-password', data),

  // User Dashboard
  userDashboard: () => apiGet('/web/api/user/dashboard'),
  updateEmail: (data: any) => apiPost('/web/api/account/email', data),
  updatePassword: (data: any) => apiPost('/web/api/account/password', data),
  donations: () => apiGet('/web/api/donation'),
  initDonation: (data: any) => apiPost('/web/api/donation/init', data),
  votes: () => apiGet('/web/api/vote'),
  submitVote: (data: any) => apiPost('/web/api/vote/submit', data),

  // Reseller
  resellerSearchChar: (q: string) => apiGet('/web/api/reseller/char-search', { params: { q, search: q } }),
  resellerAddSilk: (data: any) => apiPost('/web/api/reseller/add-silk', data),
  resellerLogs: (params?: any) => apiGet('/web/api/reseller/logs', { params }),

  // Admin Panel
  adminHome: () => apiGet('/web/api/admin-panel/home'),
  adminFinancial: () => apiGet('/web/api/admin-panel/stats/financial'),
  adminDonateLogs: (params?: any) => apiGet('/web/api/admin-panel/logs/donate', { params }),
  adminResellerLogs: (params?: any) => apiGet('/web/api/admin-panel/logs/reseller', { params }),

  adminNews: () => apiGet('/web/api/admin-panel/news'),
  adminSaveNews: (data: any) => {
    const id = data.newsId ?? data.NewsId ?? data.id ?? data.Id
    return id ? apiPut(`/web/api/admin-panel/news/${id}`, data) : apiPost('/web/api/admin-panel/news', data)
  },
  adminDeleteNews: (id: number | string) => apiDelete(`/web/api/admin-panel/news/${id}`),

  adminDownloads: () => apiGet('/web/api/admin-panel/downloads'),
  adminSaveDownload: (data: any) => {
    const id = data.linkId ?? data.LinkId ?? data.id ?? data.Id
    return id ? apiPut(`/web/api/admin-panel/downloads/${id}`, data) : apiPost('/web/api/admin-panel/downloads', data)
  },
  adminDeleteDownload: (id: number | string) => apiDelete(`/web/api/admin-panel/downloads/${id}`),

  adminPages: () => apiGet('/web/api/admin-panel/pages'),
  adminSavePage: (data: any) => {
    const id = data.pageId ?? data.PageId ?? data.id ?? data.Id
    return id ? apiPut(`/web/api/admin-panel/pages/${id}`, data) : apiPost('/web/api/admin-panel/pages', data)
  },
  adminDeletePage: (id: number | string) => apiDelete(`/web/api/admin-panel/pages/${id}`),

  adminSettings: () => apiGet('/web/api/admin-panel/settings'),
  adminSaveSettings: (data: any) => apiPut('/web/api/admin-panel/settings', data),

  adminRankingTabs: () => apiGet('/web/api/admin-panel/ranking-tabs'),
  adminSaveRankingTab: (data: any) => {
    const id = data.tabId ?? data.TabId ?? data.id ?? data.Id
    return id ? apiPut(`/web/api/admin-panel/ranking-tabs/${id}`, data) : apiPost('/web/api/admin-panel/ranking-tabs', data)
  },
  adminDeleteRankingTab: (id: number | string) => apiDelete(`/web/api/admin-panel/ranking-tabs/${id}`),

  adminStreams: () => apiGet('/web/api/admin-panel/streams'),
  adminSaveStream: (data: any) => {
    const id = data.streamId ?? data.StreamId ?? data.id ?? data.Id
    return id ? apiPut(`/web/api/admin-panel/streams/${id}`, data) : apiPost('/web/api/admin-panel/streams', data)
  },
  adminDeleteStream: (id: number | string) => apiDelete(`/web/api/admin-panel/streams/${id}`),

  adminDonationProviders: () => apiGet('/web/api/admin-panel/donation-providers'),
  adminSaveDonationProvider: (data: any) => {
    const code = data.providerCode ?? data.ProviderCode
    return code ? apiPut(`/web/api/admin-panel/donation-providers/${encodeURIComponent(code)}`, data) : apiPost('/web/api/admin-panel/donation-providers', data)
  },
  adminDeleteDonationProvider: (id: number | string) => apiDelete(`/web/api/admin-panel/donation-providers/${id}`),

  adminPlayers: (params?: any) => apiGet('/web/api/admin-panel/players', { params }),
  adminPlayerDetail: (id: string | number) => apiGet('/web/api/admin-panel/players/detail', { params: { id, charId: id } }),
  adminPlayerLogs: (id: string | number, params?: any) => apiGet('/web/api/admin-panel/players/logs', { params: { id, charId: id, ...params } }),
  adminPetInventory: (petId: string | number) => apiGet('/web/api/admin-panel/items/pet-inventory', { params: { cosId: petId, petId, id: petId } }),
  adminSearchItems: (q: string) => apiGet('/web/api/admin-panel/items/search', { params: { q, search: q } }),
  adminAddItem: (data: any) => apiPost('/web/api/admin-panel/players/items/add', data),
  adminDeleteItem: (data: any) => apiPost('/web/api/admin-panel/players/items/delete', data)
}

export default http
