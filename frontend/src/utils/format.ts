/**
 * Veyra Online — Formatting, Safe Field Access & SRO Asset Helpers
 * Handles both camelCase and PascalCase API payloads seamlessly.
 */

export function pick<T = any>(obj: any, keys: string[], fallback?: T): T {
  if (!obj || typeof obj !== 'object') return fallback as T
  for (const k of keys) {
    if (obj[k] !== undefined && obj[k] !== null) return obj[k] as T
  }
  return fallback as T
}

export function formatNumber(n: number | string | null | undefined): string {
  const num = Number(n ?? 0)
  if (Number.isNaN(num)) return '0'
  return num.toLocaleString('en-US')
}

export function formatBytes(bytes?: number | string | null): string {
  const n = Number(bytes ?? 0)
  if (!n || Number.isNaN(n) || n <= 0) return ''
  const units = ['B', 'KB', 'MB', 'GB', 'TB']
  let val = n
  let idx = 0
  while (val >= 1024 && idx < units.length - 1) {
    val /= 1024
    idx++
  }
  return `${val >= 10 || idx === 0 ? val.toFixed(0) : val.toFixed(2)} ${units[idx]}`
}

export function buildStreamUrl(platform?: string | null, channel?: string | null): string {
  const ch = String(channel ?? '').trim()
  if (!ch) return '#'
  if (/^https?:\/\//i.test(ch)) return ch
  const p = String(platform ?? '').toLowerCase()
  const clean = ch.replace(/^@/, '')
  if (p.includes('youtube') || p === 'yt') return `https://www.youtube.com/@${encodeURIComponent(clean)}`
  if (p.includes('kick')) return `https://kick.com/${encodeURIComponent(clean)}`
  return `https://www.twitch.tv/${encodeURIComponent(clean)}`
}

/**
 * Classic Silkroad Online gold digit colorizer.
 * Returns HTML string with spans colored by magnitude (white -> yellow -> amber -> orange -> pink -> violet -> cyan).
 */
export function formatGoldHtml(amount: number | string | null | undefined): string {
  const raw = Math.max(0, Math.floor(Number(amount ?? 0)))
  if (!raw || Number.isNaN(raw)) return '<span class="sro-gold-1">0</span>'
  const str = raw.toString()
  const len = str.length
  let out = ''
  for (let i = 0; i < len; i++) {
    const posFromRight = len - 1 - i
    let cls = 'sro-gold-1'
    if (posFromRight >= 9) cls = 'sro-gold-7'
    else if (posFromRight >= 8) cls = 'sro-gold-6'
    else if (posFromRight >= 7) cls = 'sro-gold-5'
    else if (posFromRight >= 6) cls = 'sro-gold-4'
    else if (posFromRight >= 5) cls = 'sro-gold-3'
    else if (posFromRight >= 3) cls = 'sro-gold-2'
    out += `<span class="${cls}">${str[i]}</span>`
    if (posFromRight > 0 && posFromRight % 3 === 0) {
      out += '<span class="sro-gold-sep">,</span>'
    }
  }
  return out
}

export function getGoldTierLabel(amount: number | string | null | undefined): { label: string; color: string } {
  const n = Number(amount ?? 0)
  if (n >= 1_000_000_000) return { label: 'Imperial', color: '#67e8f9' }
  if (n >= 100_000_000) return { label: 'Mythic', color: '#c084fc' }
  if (n >= 10_000_000) return { label: 'Royal', color: '#f472b6' }
  if (n >= 1_000_000) return { label: 'Noble', color: '#fb923c' }
  return { label: 'Standard', color: '#fde68a' }
}

export function timeAgo(dateInput: string | number | Date | null | undefined): string {
  if (!dateInput) return ''
  const d = new Date(dateInput)
  if (Number.isNaN(d.getTime())) return String(dateInput)
  const diff = Math.floor((Date.now() - d.getTime()) / 1000)
  if (diff < 0) return 'just now'
  if (diff < 60) return `${diff}s ago`
  if (diff < 3600) return `${Math.floor(diff / 60)}m ago`
  if (diff < 86400) return `${Math.floor(diff / 3600)}h ago`
  if (diff < 604800) return `${Math.floor(diff / 86400)}d ago`
  return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' })
}

export function formatDate(dateInput: string | number | Date | null | undefined): string {
  if (!dateInput) return '—'
  const d = new Date(dateInput)
  if (Number.isNaN(d.getTime())) return String(dateInput)
  return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' })
}

export function formatDateTime(dateInput: string | number | Date | null | undefined): string {
  if (!dateInput) return '—'
  const d = new Date(dateInput)
  if (Number.isNaN(d.getTime())) return String(dateInput)
  return d.toLocaleString('en-US', {
    month: 'short',
    day: 'numeric',
    hour: '2-digit',
    minute: '2-digit'
  })
}

export function formatCountdown(targetIso: string | number | Date | null | undefined, nowMs = Date.now()): string {
  if (!targetIso) return '00:00:00'
  const target = new Date(targetIso).getTime()
  const diff = Math.max(0, Math.floor((target - nowMs) / 1000))
  const days = Math.floor(diff / 86400)
  const hrs = Math.floor((diff % 86400) / 3600)
  const mins = Math.floor((diff % 3600) / 60)
  const secs = diff % 60
  const pad = (x: number) => x.toString().padStart(2, '0')
  if (days > 0) return `${days}d ${pad(hrs)}:${pad(mins)}:${pad(secs)}`
  return `${pad(hrs)}:${pad(mins)}:${pad(secs)}`
}

export function getRaceIcon(race?: string | number | null): string {
  const s = String(race ?? '').toLowerCase()
  if (s === '1' || s.includes('eu') || s.includes('euro')) return '/assets/images/com_kindred_europe.png'
  return '/assets/images/com_kindred_china.png'
}

export function getRaceLabel(race?: string | number | null): string {
  const s = String(race ?? '').toLowerCase()
  if (s === '1' || s.includes('eu') || s.includes('euro')) return 'Europe'
  return 'China'
}

export function getJobIcon(jobType?: string | number | null): string {
  const s = String(jobType ?? '').toLowerCase()
  if (s === '1' || s.includes('trader') || s.includes('merchant')) return '/assets/images/com_job_merchant.png'
  if (s === '2' || s.includes('thief') || s.includes('robber')) return '/assets/images/com_job_thief.png'
  if (s === '3' || s.includes('hunter') || s.includes('guard')) return '/assets/images/com_job_hunter.png'
  return ''
}

export function getJobLabel(jobType?: string | number | null): string {
  const s = String(jobType ?? '').toLowerCase()
  if (s === '1' || s.includes('trader') || s.includes('merchant')) return 'Trader'
  if (s === '2' || s.includes('thief') || s.includes('robber')) return 'Thief'
  if (s === '3' || s.includes('hunter') || s.includes('guard')) return 'Hunter'
  return 'None'
}

export function getVipIcon(level?: number | string | null): string {
  const lv = Number(level ?? 0)
  if (lv >= 1 && lv <= 6) return `/assets/images/viplevel_${lv}.jpg`
  return ''
}

export function getHonorIcon(rank?: number | string | null): string {
  const r = Number(rank ?? 0)
  if (r >= 1 && r <= 5) return `/assets/images/com_honor_level_${r}.png`
  return ''
}

export function getCharPortrait(modelId?: number | string | null, animated = true): string {
  const id = Number(modelId ?? 14717)
  if (!id || Number.isNaN(id)) return '/assets/images/chars/14717.png'
  return animated ? `/assets/images/chars_cards/${id}.gif` : `/assets/images/chars/${id}.png`
}

export function getCharFallback(modelId?: number | string | null): string {
  const id = Number(modelId ?? 14717)
  if ((id >= 14717 && id <= 14742) || (id >= 1907 && id <= 1932)) return `/assets/images/chars/${id}.png`
  return '/assets/images/chars/14717.png'
}

const UNIQUE_ART_V = '?v=sro3'

export function getUniqueIcon(codeName?: string | null): string {
  if (!codeName) return `/assets/images/uniques/MOB_CH_TIGERWOMAN.png${UNIQUE_ART_V}`
  const c = String(codeName).toUpperCase()
  const known = [
    'MOB_AM_IVY',
    'MOB_CH_TIGERWOMAN',
    'MOB_EU_KERBEROS',
    'MOB_KK_ISYUTARU',
    'MOB_OA_URUCHI',
    'MOB_RM_ROC',
    'MOB_RM_TAHOMET',
    'MOB_TK_BONELORD',
    'MOB_TQ_WHITESNAKE',
    'MOB_ARABIA_MUSTAFA',
    'MOB_ARABIA_KARKADANN',
    'MOB_ARABIA_KHULOOD'
  ]
  for (const k of known) {
    if (c.includes(k)) return `/assets/images/uniques/${k}.png${UNIQUE_ART_V}`
  }
  if (c.includes('TIGER')) return `/assets/images/uniques/MOB_CH_TIGERWOMAN.png${UNIQUE_ART_V}`
  if (c.includes('URUCHI')) return `/assets/images/uniques/MOB_OA_URUCHI.png${UNIQUE_ART_V}`
  if (c.includes('ISY')) return `/assets/images/uniques/MOB_KK_ISYUTARU.png${UNIQUE_ART_V}`
  if (c.includes('LORD') || c.includes('YARKAN')) return `/assets/images/uniques/MOB_TK_BONELORD.png${UNIQUE_ART_V}`
  if (c.includes('SHY') || c.includes('DEMON') || c.includes('TAHOMET')) return `/assets/images/uniques/MOB_RM_TAHOMET.png${UNIQUE_ART_V}`
  if (c.includes('CERB') || c.includes('KERB')) return `/assets/images/uniques/MOB_EU_KERBEROS.png${UNIQUE_ART_V}`
  if (c.includes('IVY')) return `/assets/images/uniques/MOB_AM_IVY.png${UNIQUE_ART_V}`
  if (c.includes('MUSTAFA') || c.includes('MERIKH')) return `/assets/images/uniques/MOB_ARABIA_MUSTAFA.png${UNIQUE_ART_V}`
  if (c.includes('KARKADANN')) return `/assets/images/uniques/MOB_ARABIA_KARKADANN.png${UNIQUE_ART_V}`
  if (c.includes('KHULOOD')) return `/assets/images/uniques/MOB_ARABIA_KHULOOD.png${UNIQUE_ART_V}`
  if (c.includes('ROC')) return `/assets/images/uniques/MOB_RM_ROC.png${UNIQUE_ART_V}`
  if (c.includes('SNAKE') || c.includes('MEDUSA')) return `/assets/images/uniques/MOB_TQ_WHITESNAKE.png${UNIQUE_ART_V}`
  return `/assets/images/uniques/MOB_RM_ROC.png${UNIQUE_ART_V}`
}

export function getGuildCrestUrl(crest?: string | null): string {
  if (!crest) return ''
  if (crest.startsWith('data:image') || crest.startsWith('http') || crest.startsWith('/')) return crest
  return `data:image/png;base64,${crest}`
}

export function onImgFallback(e: Event, fallback = '/assets/images/slot.png') {
  const img = e.target as HTMLImageElement | null
  if (!img || img.dataset.fbApplied) return
  img.dataset.fbApplied = '1'
  img.src = fallback
}

export function getHwanTitle(hwan?: number | string | null, race?: string | number | null): string {
  if (typeof hwan === 'string' && hwan.trim() && Number.isNaN(Number(hwan))) return hwan
  const lvl = Number(hwan ?? 0)
  const isEu = String(race ?? '').toLowerCase().includes('eu') || String(race) === '1'
  const ch = ['', 'Captain', 'General', 'Senior General', 'Chief General', 'Vice Lord', 'General Lord']
  const eu = ['', 'Knight', 'Baronet', 'Baron', 'Count', 'Marquis', 'Duke']
  const arr = isEu ? eu : ch
  return arr[lvl] || ''
}

export function getSoxBadgeInfo(soxType?: string | null): { label: string; cls: string } {
  const t = String(soxType ?? 'Normal').toLowerCase()
  if (t.includes('sun') || t.includes('egypt') || t.includes('legend')) return { label: t.includes('egypt') ? 'Egyptian' : t.includes('legend') ? 'Legend' : 'Seal of Sun', cls: 'sox-sun' }
  if (t.includes('moon') || t.includes('som')) return { label: 'Seal of Moon', cls: 'sox-moon' }
  if (t.includes('nova') || t.includes('myth')) return { label: 'Seal of Nova', cls: 'sox-nova' }
  if (t.includes('star') || t.includes('sos')) return { label: 'Seal of Star', cls: 'sox-star' }
  return { label: '', cls: 'sox-normal' }
}

/**
 * Normalize an item DTO (camelCase or PascalCase) into a consistent TooltipItem shape.
 */
export interface NormalizedItem {
  id?: number | string
  slot?: number
  name: string
  codeName?: string
  icon: string
  plus: number
  advance: number
  degree?: number | string
  soxType: string
  soxName?: string
  sortOfItem?: string
  mountingPart?: string
  whiteStats: any[]
  blueStats: any[]
  durability?: string | number
  maxDurability?: string | number
  requiredLevel?: number | string
  masteryLevel?: string | number
  gender?: string
  race?: string
  expiry?: string
  itemPoints?: number
  amount?: number
  price?: number
  variance?: number
  raw: any
}

export function normalizeItem(raw: any): NormalizedItem {
  if (!raw) {
    return {
      name: 'Unknown Item',
      icon: '/assets/images/slot.png',
      plus: 0,
      advance: 0,
      soxType: 'Normal',
      whiteStats: [],
      blueStats: [],
      raw: {}
    }
  }
  const st = raw.stats && typeof raw.stats === 'object' && !Array.isArray(raw.stats) ? raw.stats : null
  const soxRaw = pick<string>(raw, ['soxType', 'SoxType', 'rarity', 'Rarity', 'sealType', 'SealType'], st ? pick(st, ['soxType', 'SoxType'], 'Normal') : 'Normal')

  let whiteStats: any[] = []
  if (Array.isArray(raw.whiteStats ?? raw.WhiteStats)) {
    whiteStats = raw.whiteStats ?? raw.WhiteStats
  } else if (Array.isArray(raw.stats ?? raw.Stats)) {
    whiteStats = raw.stats ?? raw.Stats
  } else if (st) {
    const pairs: [string, string | null | undefined][] = [
      ['Phy. atk. pwr', pick<string>(st, ['phyAttack', 'PhyAttack'])],
      ['Mag. atk. pwr', pick<string>(st, ['magAttack', 'MagAttack'])],
      ['Phy. def. pwr', pick<string>(st, ['phyDefense', 'PhyDefense'])],
      ['Mag. def. pwr', pick<string>(st, ['magDefense', 'MagDefense'])],
      ['Attack rate', pick<string>(st, ['hit', 'Hit'])],
      ['Parry rate', pick<string>(st, ['parry', 'Parry'])],
      ['Critical', pick<string>(st, ['critical', 'Critical'])],
      ['Blocking ratio', pick<string>(st, ['block', 'Block'])],
      ['Phy. reinforce', pick<string>(st, ['phyReinforce', 'PhyReinforce'])],
      ['Mag. reinforce', pick<string>(st, ['magReinforce', 'MagReinforce'])],
      ['Phy. absorption', pick<string>(st, ['phyAbsorption', 'PhyAbsorption'])],
      ['Mag. absorption', pick<string>(st, ['magAbsorption', 'MagAbsorption'])]
    ]
    whiteStats = pairs.filter(([, v]) => v !== null && v !== undefined && String(v).trim() !== '').map(([label, value]) => ({ label, value }))
  }

  let blueStats: any[] = []
  if (Array.isArray(raw.blueStats ?? raw.BlueStats)) {
    blueStats = raw.blueStats ?? raw.BlueStats
  } else if (st && Array.isArray(st.blues ?? st.Blues)) {
    blueStats = st.blues ?? st.Blues
  } else if (Array.isArray(raw.magParams ?? raw.MagParams)) {
    blueStats = raw.magParams ?? raw.MagParams
  } else if (Array.isArray(raw.blues ?? raw.Blues)) {
    blueStats = raw.blues ?? raw.Blues
  }

  const degreeRaw = pick(raw, ['degree', 'Degree', 'itemDegree', 'ItemDegree'], st ? pick(st, ['degreeNumber', 'DegreeNumber', 'degree', 'Degree']) : undefined)
  const amtRaw = pick(raw, ['amount', 'Amount', 'quantity', 'Quantity'], st ? pick(st, ['amount', 'Amount'], pick(raw, ['data', 'Data'], 1)) : pick(raw, ['data', 'Data'], 1))
  const itemPtsRaw = Number(pick(raw, ['itemPoints', 'ItemPoints', 'itemScore', 'ItemScore', 'points', 'Points'], st ? pick(st, ['itemPoints', 'ItemPoints'], 0) : 0))

  return {
    id: pick(raw, ['itemId64', 'ItemId64', 'id', 'Id', 'itemId', 'ItemId', 'serial64', 'Serial64', 'id64', 'Id64']),
    slot: Number(pick(raw, ['slot', 'Slot'], -1)),
    name: pick(raw, ['name', 'Name', 'itemName', 'ItemName', 'realName', 'RealName'], 'Unknown Item'),
    codeName: pick(raw, ['codeName', 'CodeName', 'codeName128', 'CodeName128'], ''),
    icon: pick(raw, ['icon', 'Icon', 'iconUrl', 'IconUrl', 'itemIconUrl', 'ItemIconUrl', 'image', 'Image'], '/assets/images/slot.png'),
    plus: Number(pick(raw, ['plus', 'Plus', 'optLevel', 'OptLevel'], 0)),
    advance: Number(pick(raw, ['advance', 'Advance', 'advElixir', 'AdvElixir', 'advancedElixir', 'AdvancedElixir'], st ? pick(st, ['advance', 'Advance'], 0) : 0)),
    degree: degreeRaw,
    soxType: String(soxRaw || 'Normal'),
    soxName: pick(raw, ['soxName', 'SoxName'], st ? pick(st, ['soxName', 'SoxName']) : undefined),
    sortOfItem: pick(raw, ['sortOfItem', 'SortOfItem', 'type', 'Type', 'category', 'Category'], st ? pick(st, ['itemType', 'ItemType']) : undefined),
    mountingPart: pick(raw, ['mountingPart', 'MountingPart', 'slotName', 'SlotName'], st ? pick(st, ['mountingPart', 'MountingPart']) : undefined),
    whiteStats,
    blueStats,
    durability: pick(raw, ['durability', 'Durability'], st ? pick(st, ['durability', 'Durability']) : undefined),
    maxDurability: pick(raw, ['maxDurability', 'MaxDurability']),
    requiredLevel: pick(raw, ['requiredLevel', 'RequiredLevel', 'reqLevel', 'ReqLevel', 'level', 'Level'], st ? pick(st, ['reqLevel', 'ReqLevel']) : undefined),
    masteryLevel: pick(raw, ['masteryLevel', 'MasteryLevel'], st ? pick(st, ['masteryLevel', 'MasteryLevel']) : undefined),
    gender: pick(raw, ['gender', 'Gender'], st ? pick(st, ['gender', 'Gender']) : undefined),
    race: pick(raw, ['race', 'Race', 'country', 'Country'], st ? pick(st, ['race', 'Race']) : undefined),
    expiry: pick(raw, ['expiry', 'Expiry', 'expireDate', 'ExpireDate', 'expiration', 'Expiration', 'endDate', 'EndDate'], st ? pick(st, ['timeEnd', 'TimeEnd']) : undefined),
    itemPoints: itemPtsRaw || undefined,
    amount: Number(amtRaw ?? 1),
    price: Number(pick(raw, ['price', 'Price', 'goldPrice', 'GoldPrice'], 0)) || undefined,
    variance: Number(pick(raw, ['variance', 'Variance'], 0)) || undefined,
    raw
  }
}

export function extractArray(res: any): any[] {
  if (!res) return []
  if (Array.isArray(res)) return res
  const d = res.data ?? res.Data ?? res.items ?? res.Items ?? res.list ?? res.List ?? res.results ?? res.Results
  if (Array.isArray(d)) return d
  if (d && typeof d === 'object') {
    const inner = d.items ?? d.Items ?? d.list ?? d.List ?? d.records ?? d.Records ?? d.data ?? d.Data ?? d.rows ?? d.Rows
    if (Array.isArray(inner)) return inner
  }
  return []
}

export function extractTotal(res: any, fallbackLen = 0): number {
  if (!res) return fallbackLen
  const d = res.data ?? res.Data ?? res
  const total = pick<number>(d, ['total', 'Total', 'totalCount', 'TotalCount', 'count', 'Count'],
    pick<number>(res, ['total', 'Total', 'totalCount', 'TotalCount'], fallbackLen))
  return Number(total ?? fallbackLen)
}
