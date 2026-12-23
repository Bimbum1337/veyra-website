/// <reference types="vite/client" />

declare interface Window {
  APP_CONFIG?: {
    API_URL?: string
    FRONTEND_URL?: string
    SITE_NAME?: string
  }
}

declare module '*.vue' {
  import type { DefineComponent } from 'vue'
  const component: DefineComponent<Record<string, unknown>, Record<string, unknown>, unknown>
  export default component
}
