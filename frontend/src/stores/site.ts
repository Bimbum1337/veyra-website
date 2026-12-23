import { defineStore } from 'pinia'
import { api } from '@/api/client'
import { extractArray, pick } from '@/utils/format'

export interface ToastItem {
  id: number
  type: 'success' | 'error' | 'info' | 'warning'
  title?: string
  message: string
}

export interface ConfirmOptions {
  title: string
  message: string
  confirmText?: string
  cancelText?: string
  danger?: boolean
}

export interface NavPage {
  id?: number | string
  slug: string
  title: string
}

let toastSeq = 1
let confirmResolver: ((ok: boolean) => void) | null = null

export const useSiteStore = defineStore('site', {
  state: () => ({
    loaded: false,
    siteName: window.APP_CONFIG?.SITE_NAME || 'Veyra Online',
    onlinePlayers: 0,
    maxPlayers: 1000,
    totalAccounts: 0,
    totalGuilds: 0,
    serverStatus: 'Online',
    cap: '130',
    raceMode: 'CH / EU',
    masteryCap: '260',
    maxDegree: '15D',
    rates: {
      exp: '3x / 2x',
      drop: '5x',
      gold: '3x',
      alchemy: 'Custom'
    },
    fortresses: [] as any[],
    jobStats: { hunter: 42, thief: 35, trader: 23 },
    discordUrl: 'https://discord.gg/3X8cK2gSjd',
    pages: [] as NavPage[],
    settings: {} as Record<string, any>,
    serverTimeOffsetMs: 0,
    nowMs: Date.now(),
    clockTimer: null as number | null,
    toasts: [] as ToastItem[],
    confirmState: {
      open: false,
      title: '',
      message: '',
      confirmText: 'Confirm',
      cancelText: 'Cancel',
      danger: false
    }
  }),
  getters: {
    serverNow: (state) => new Date(state.nowMs + state.serverTimeOffsetMs)
  },
  actions: {
    startClock() {
      if (this.clockTimer !== null) return
      this.clockTimer = window.setInterval(() => {
        this.nowMs = Date.now()
      }, 1000)
    },
    stopClock() {
      if (this.clockTimer !== null) {
        clearInterval(this.clockTimer)
        this.clockTimer = null
      }
    },
    notify(message: string, type: ToastItem['type'] = 'info', title?: string, duration = 4200) {
      const id = toastSeq++
      this.toasts.push({ id, type, title, message })
      window.setTimeout(() => {
        this.dismissToast(id)
      }, duration)
    },
    dismissToast(id: number) {
      this.toasts = this.toasts.filter((t) => t.id !== id)
    },
    confirm(opts: ConfirmOptions): Promise<boolean> {
      this.confirmState = {
        open: true,
        title: opts.title,
        message: opts.message,
        confirmText: opts.confirmText || 'Confirm',
        cancelText: opts.cancelText || 'Cancel',
        danger: Boolean(opts.danger)
      }
      return new Promise((resolve) => {
        confirmResolver = resolve
      })
    },
    resolveConfirm(ok: boolean) {
      this.confirmState.open = false
      if (confirmResolver) {
        confirmResolver(ok)
        confirmResolver = null
      }
    },
    async loadHome() {
      try {
        const res = await api.home()
        const d = res?.data ?? res?.Data ?? res ?? {}
        const stats = d.stats ?? d.Stats ?? d
        this.onlinePlayers = Number(pick(stats, ['onlinePlayers', 'OnlinePlayers', 'online', 'Online'], 0))
        this.maxPlayers = Number(pick(stats, ['maxPlayers', 'MaxPlayers', 'capacity', 'Capacity'], pick(d, ['maxPlayers', 'MaxPlayers'], 1000))) || 1000
        this.totalAccounts = Number(pick(stats, ['totalAccounts', 'TotalAccounts', 'totalCharacters', 'TotalCharacters', 'accounts', 'Accounts'], 0))
        this.totalGuilds = Number(pick(stats, ['totalGuilds', 'TotalGuilds', 'guilds', 'Guilds'], 0))
        this.serverStatus = String(pick(d, ['serverStatus', 'ServerStatus', 'status', 'Status'], 'Online'))

        const srvTime = pick<string>(d, ['serverTime', 'ServerTime'])
        if (srvTime) {
          const parsed = new Date(srvTime).getTime()
          if (!Number.isNaN(parsed)) {
            this.serverTimeOffsetMs = parsed - Date.now()
          }
        }

        const fw = pick<any[]>(d, ['fortresses', 'Fortresses', 'fortressWar', 'FortressWar'])
        if (Array.isArray(fw)) this.fortresses = fw

        const job = pick<any>(d, ['jobStats', 'JobStats', 'jobStatistics', 'JobStatistics'])
        if (job && typeof job === 'object') {
          this.jobStats = {
            hunter: Number(pick(job, ['hunter', 'Hunter', 'hunters', 'Hunters'], 40)),
            thief: Number(pick(job, ['thief', 'Thief', 'thieves', 'Thieves'], 35)),
            trader: Number(pick(job, ['trader', 'Trader', 'traders', 'Traders'], 25))
          }
        }

        const settings = pick<any>(d, ['settings', 'Settings'], {})
        if (settings && typeof settings === 'object') {
          this.settings = settings
          const srvDiscord = String(pick(settings, ['discordUrl', 'DiscordUrl', 'discord', 'Discord'], '') || '').trim()
          if (srvDiscord && !srvDiscord.includes('discord.gg/veyraonline') && !srvDiscord.includes('YOUR_INVITE')) {
            this.discordUrl = srvDiscord
          }
          this.cap = String(pick(settings, ['ServerCap', 'serverCap', 'cap', 'Cap'], this.cap))
          this.raceMode = String(pick(settings, ['ServerRaces', 'serverRaces', 'races', 'Races'], this.raceMode))
          this.masteryCap = String(pick(settings, ['MasteryCap', 'masteryCap'], this.masteryCap))
          this.maxDegree = String(pick(settings, ['MaxDegree', 'maxDegree'], this.maxDegree))
          this.rates.exp = String(pick(settings, ['ExpRate', 'expRate'], this.rates.exp))
          this.rates.drop = String(pick(settings, ['DropRate', 'dropRate'], this.rates.drop))
          this.rates.gold = String(pick(settings, ['GoldRate', 'goldRate'], this.rates.gold))
          this.rates.alchemy = String(pick(settings, ['AlchemyRate', 'alchemyRate'], this.rates.alchemy))
        }
        this.loaded = true
      } catch {
        this.loaded = true
      }
    },
    async loadPages() {
      try {
        const res = await api.pages()
        const list = extractArray(res)
        this.pages = list
          .map((p: any) => ({
            id: pick(p, ['pageId', 'PageId', 'id', 'Id']),
            slug: String(pick(p, ['slug', 'Slug'], '')),
            title: String(pick(p, ['title', 'Title', 'name', 'Name'], 'Info Page'))
          }))
          .filter((p) => p.slug)
      } catch {
        this.pages = []
      }
    }
  }
})
