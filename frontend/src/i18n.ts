import { createI18n } from 'vue-i18n'
import en from '@/locales/en.json'

const savedLocale = localStorage.getItem('Veyra-Locale') || 'en'

export const i18n = createI18n({
  legacy: false,
  locale: savedLocale,
  fallbackLocale: 'en',
  missingWarn: false,
  fallbackWarn: false,
  messages: {
    en
  }
})

export const SUPPORTED_LOCALES = [
  { code: 'en', label: 'EN', name: 'English' },
  { code: 'ar', label: 'AR', name: 'العربية' },
  { code: 'de', label: 'DE', name: 'Deutsch' },
  { code: 'es', label: 'ES', name: 'Español' },
  { code: 'zh', label: 'ZH', name: '中文' },
  { code: 'vi', label: 'VI', name: 'Tiếng Việt' },
  { code: 'pt', label: 'PT', name: 'Português' }
]

const localeLoaders = import.meta.glob('./locales/*.json')

export async function setAppLocale(code: string) {
  const safeCode = SUPPORTED_LOCALES.some((l) => l.code === code) ? code : 'en'
  const globalI18n = i18n.global as any
  if (!globalI18n.availableLocales.includes(safeCode)) {
    const loader = localeLoaders[`./locales/${safeCode}.json`]
    if (loader) {
      const mod: any = await loader()
      globalI18n.setLocaleMessage(safeCode, mod.default || mod)
    }
  }
  globalI18n.locale.value = safeCode
  localStorage.setItem('Veyra-Locale', safeCode)
  document.documentElement.lang = safeCode
  document.documentElement.dir = safeCode === 'ar' ? 'rtl' : 'ltr'
}

// Auto-restore saved locale & RTL direction on boot
if (typeof window !== 'undefined') {
  const bootLocale = SUPPORTED_LOCALES.some((l) => l.code === savedLocale) ? savedLocale : 'en'
  if (bootLocale !== 'en') {
    void setAppLocale(bootLocale)
  } else {
    document.documentElement.lang = 'en'
    document.documentElement.dir = 'ltr'
  }
}

export default i18n
