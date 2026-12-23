import { defineStore } from 'pinia'
import { api, setUnauthorizedHandler } from '@/api/client'
import { pick } from '@/utils/format'

export interface UserState {
  token: string
  username: string
  email: string
  role: string
  isAdmin: boolean
  isReseller: boolean
  silk: number
  silkGift: number
  silkPoint: number
}

export const useAuthStore = defineStore('auth', {
  state: (): UserState => ({
    token: localStorage.getItem('Veyra-Token') || localStorage.getItem('User-Token') || '',
    username: localStorage.getItem('Veyra-User') || localStorage.getItem('User-Name') || '',
    email: localStorage.getItem('Veyra-Email') || '',
    role: localStorage.getItem('Veyra-Role') || 'user',
    isAdmin: localStorage.getItem('IsAdmin') === 'true',
    isReseller: localStorage.getItem('IsReseller') === 'true',
    silk: 0,
    silkGift: 0,
    silkPoint: 0
  }),
  getters: {
    isAuthenticated: (state) => Boolean(state.token),
    displayRole: (state) => (state.isAdmin ? 'Administrator' : state.isReseller ? 'Reseller' : 'Warrior')
  },
  actions: {
    init() {
      setUnauthorizedHandler(() => {
        this.clearSession()
      })
    },
    setSession(payload: any, fallbackUsername = '') {
      const data = payload?.data ?? payload?.Data ?? payload ?? {}
      const token = pick<string>(data, ['token', 'Token', 'accessToken', 'AccessToken', 'jwt', 'Jwt'], '')
      const userObj = pick<any>(data, ['user', 'User', 'account', 'Account'], data)
      const username = pick<string>(userObj, ['username', 'Username', 'strUserID', 'StrUserID', 'userName', 'UserName', 'name', 'Name'], fallbackUsername)
      const email = pick<string>(userObj, ['email', 'Email', 'emailAddress', 'EmailAddress'], '')
      const role = String(pick<string>(userObj, ['role', 'Role'], '') || pick<string>(data, ['role', 'Role'], 'user')).toLowerCase()
      const isAdmin = Boolean(pick(data, ['isAdmin', 'IsAdmin'], pick(userObj, ['isAdmin', 'IsAdmin'], role === 'admin' || role === 'gm')))
      const isReseller = Boolean(pick(data, ['isReseller', 'IsReseller'], pick(userObj, ['isReseller', 'IsReseller'], role === 'reseller')))

      this.token = token
      this.username = username
      this.email = email
      this.role = isAdmin ? 'admin' : isReseller ? 'reseller' : role || 'user'
      this.isAdmin = isAdmin
      this.isReseller = isReseller

      if (token) {
        localStorage.setItem('Veyra-Token', token)
        localStorage.setItem('User-Token', token)
      }
      localStorage.setItem('Veyra-User', username)
      localStorage.setItem('User-Name', username)
      localStorage.setItem('Veyra-Email', email)
      localStorage.setItem('Veyra-Role', this.role)
      localStorage.setItem('IsAdmin', String(isAdmin))
      localStorage.setItem('IsReseller', String(isReseller))
    },
    clearSession() {
      this.token = ''
      this.username = ''
      this.email = ''
      this.role = 'user'
      this.isAdmin = false
      this.isReseller = false
      this.silk = 0
      this.silkGift = 0
      this.silkPoint = 0
      localStorage.removeItem('Veyra-Token')
      localStorage.removeItem('User-Token')
      localStorage.removeItem('Admin-Token')
      localStorage.removeItem('Veyra-User')
      localStorage.removeItem('User-Name')
      localStorage.removeItem('Veyra-Email')
      localStorage.removeItem('Veyra-Role')
      localStorage.removeItem('IsAdmin')
      localStorage.removeItem('IsReseller')
    },
    async login(credentials: { username: string; password: string; captcha?: string; captchaId?: string }) {
      const res = await api.login({
        username: credentials.username,
        password: credentials.password,
        captchaToken: credentials.captchaId,
        captchaCode: credentials.captcha
      })
      this.setSession(res, credentials.username)
      return res
    },
    async register(payload: Record<string, any>) {
      return api.register(payload)
    },
    async logout() {
      try {
        if (this.token) await api.logout()
      } catch {
        // Ignore network errors on logout
      } finally {
        this.clearSession()
      }
    }
  }
})
