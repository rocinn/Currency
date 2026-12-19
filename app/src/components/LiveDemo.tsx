import { useEffect, useMemo, useState } from 'react'
import { RefreshCw } from 'lucide-react'
import { RATES_ATTRIBUTION_URL } from '@/config'

/**
 * Hero 里的实时换算演示（Fluent 窗口样式）。
 * 优先直连 ExchangeRate-API 开放接口（CORS 允许），失败时回退到
 * 应用截图同款的 2026-12-16 快照，保证离线也能演示。
 */

type RateMap = Record<string, number>

interface DemoCurrency {
  code: string
  name: string
  symbol: string
}

export const DEMO_CURRENCIES: DemoCurrency[] = [
  { code: 'CNY', name: '人民币', symbol: 'CN¥' },
  { code: 'USD', name: '美元', symbol: '$' },
  { code: 'EUR', name: '欧元', symbol: '€' },
  { code: 'GBP', name: '英镑', symbol: '£' },
  { code: 'JPY', name: '日元', symbol: '¥' },
  { code: 'HKD', name: '港元', symbol: 'HK$' },
]

/** 快照：1 CNY 可兑换的外币数量（2026-12-16 08:02，与官网截图一致） */
const SNAPSHOT_PER_CNY: RateMap = {
  CNY: 1,
  USD: 0.1491,
  EUR: 0.1386,
  GBP: 0.1161,
  JPY: 24.13,
  HKD: 1.168,
}
const SNAPSHOT_UPDATED_AT = '2026-12-16 08:02（快照）'

const API_URL = 'https://open.er-api.com/v6/latest/USD'

type Source = 'loading' | 'live' | 'snapshot'

function toPerCny(usdRates: RateMap): RateMap {
  const cnyPerUsd = usdRates.CNY
  const map: RateMap = { CNY: 1 }
  for (const c of DEMO_CURRENCIES) {
    if (c.code === 'CNY') continue
    map[c.code] = usdRates[c.code] / cnyPerUsd
  }
  return map
}

/** 应用同款取整习惯：大数两位小数，小数四位 */
function formatAmount(v: number): string {
  if (!Number.isFinite(v)) return '—'
  const abs = Math.abs(v)
  const maximumFractionDigits = abs >= 100 ? 2 : abs >= 1 ? 4 : 6
  return new Intl.NumberFormat('zh-CN', {
    maximumFractionDigits,
    minimumFractionDigits: 0,
  }).format(v)
}

function formatRate(v: number): string {
  if (!Number.isFinite(v)) return '—'
  return new Intl.NumberFormat('zh-CN', { maximumFractionDigits: 4 }).format(v)
}

export default function LiveDemo() {
  const [base, setBase] = useState('CNY')
  const [amountText, setAmountText] = useState('1,000')
  const [perCny, setPerCny] = useState<RateMap>(SNAPSHOT_PER_CNY)
  const [source, setSource] = useState<Source>('loading')
  const [updatedAt, setUpdatedAt] = useState(SNAPSHOT_UPDATED_AT)
  const [tick, setTick] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    setSource('loading')
    fetch(API_URL, { signal: controller.signal })
      .then((res) => {
        if (!res.ok) throw new Error(`HTTP ${res.status}`)
        return res.json()
      })
      .then((data) => {
        if (data?.result !== 'success' || !data?.rates?.CNY) throw new Error('bad payload')
        setPerCny(toPerCny(data.rates as RateMap))
        setUpdatedAt(`${data.time_last_update_utc?.slice(0, 16) ?? ''} UTC`)
        setSource('live')
      })
      .catch(() => {
        setPerCny(SNAPSHOT_PER_CNY)
        setUpdatedAt(SNAPSHOT_UPDATED_AT)
        setSource('snapshot')
      })
    return () => controller.abort()
  }, [tick])

  const amount = useMemo(() => {
    const parsed = Number(amountText.replace(/[,，\s]/g, ''))
    return Number.isFinite(parsed) && parsed >= 0 ? parsed : NaN
  }, [amountText])

  const rows = useMemo(() => {
    const basePerCny = perCny[base] ?? 1
    return DEMO_CURRENCIES.map((c) => {
      const perBase = (perCny[c.code] ?? 0) / basePerCny
      return {
        ...c,
        perBase,
        value: Number.isFinite(amount) ? amount * perBase : NaN,
        isBase: c.code === base,
      }
    })
  }, [perCny, base, amount])

  return (
    <div className="w-full overflow-hidden rounded-xl border border-border bg-card shadow-fluent-window">
      {/* 窗口标题栏（Mica 质感） */}
      <div className="acrylic flex items-center gap-2 border-b border-border px-4 py-2.5">
        <img src="/images/icon.png" alt="" className="h-4 w-4 rounded-[4px]" />
        <span className="text-sm font-medium">Currency 在线体验</span>
        <span className="ml-auto flex items-center gap-1.5 text-xs text-muted-foreground">
          <span
            className={`inline-block h-2 w-2 rounded-full ${
              source === 'live'
                ? 'bg-emerald-600'
                : source === 'snapshot'
                  ? 'bg-amber-600'
                  : 'animate-pulse bg-muted-foreground/40'
            }`}
            aria-hidden
          />
          {source === 'live' ? '实时汇率' : source === 'snapshot' ? '快照汇率' : '加载中'}
        </span>
      </div>

      {/* 输入区 */}
      <div className="flex flex-wrap items-center gap-3 border-b border-border bg-secondary/60 px-4 py-3.5">
        <label htmlFor="demo-base" className="text-sm text-muted-foreground">
          基准
        </label>
        <select
          id="demo-base"
          value={base}
          onChange={(e) => setBase(e.target.value)}
          className="h-9 cursor-pointer rounded-md border border-input bg-card px-2.5 font-mono-num text-sm font-medium text-foreground outline-none transition-colors hover:bg-secondary focus-visible:ring-2 focus-visible:ring-ring"
        >
          {DEMO_CURRENCIES.map((c) => (
            <option key={c.code} value={c.code}>
              {c.code} {c.name}
            </option>
          ))}
        </select>
        <input
          id="demo-amount"
          inputMode="decimal"
          value={amountText}
          onChange={(e) => setAmountText(e.target.value)}
          aria-label="金额"
          className="h-9 min-w-0 flex-1 rounded-md border border-input bg-card px-3 text-right font-mono-num text-lg font-medium tabular-nums text-foreground outline-none transition-colors hover:bg-secondary focus-visible:ring-2 focus-visible:ring-ring"
        />
      </div>

      {/* 换算结果 */}
      <ul className="px-1.5 py-1.5">
        {rows.map((row) => (
          <li
            key={row.code}
            className={`flex items-center gap-3 rounded-md px-2.5 py-2 transition-colors ${
              row.isBase ? 'bg-accent' : 'hover:bg-secondary'
            }`}
          >
            <span className="w-12 shrink-0 rounded-[4px] bg-secondary px-1.5 py-1 text-center font-mono-num text-xs font-semibold text-secondary-foreground">
              {row.code}
            </span>
            <span className="min-w-0 flex-1">
              <span className="block truncate text-sm font-medium">{row.name}</span>
              <span className="block font-mono-num text-xs text-muted-foreground">
                1 {base} = {formatRate(row.perBase)} {row.code}
              </span>
            </span>
            <span
              className={`shrink-0 font-mono-num text-base tabular-nums ${
                row.isBase ? 'font-semibold text-accent-foreground' : 'text-foreground'
              }`}
            >
              {row.isBase ? formatAmount(Number.isFinite(amount) ? amount : NaN) : formatAmount(row.value)}
            </span>
          </li>
        ))}
      </ul>

      {/* 来源与刷新 */}
      <div className="flex flex-wrap items-center gap-x-4 gap-y-2 border-t border-border bg-secondary/60 px-4 py-2.5 text-xs text-muted-foreground">
        <span>
          更新于 {updatedAt} ·{' '}
          <a
            href={RATES_ATTRIBUTION_URL}
            target="_blank"
            rel="noreferrer"
            className="rounded-sm font-medium text-primary underline-offset-4 transition-colors hover:text-accent-foreground hover:underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          >
            Rates By Exchange Rate API
          </a>
        </span>
        <button
          type="button"
          onClick={() => setTick((t) => t + 1)}
          className="ml-auto inline-flex cursor-pointer items-center gap-1.5 rounded-md px-2 py-1 font-medium text-primary transition-colors hover:bg-accent focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
        >
          <RefreshCw className="h-3.5 w-3.5" aria-hidden />
          刷新汇率
        </button>
        <span className="w-full sm:w-auto">汇率仅供参考</span>
      </div>
    </div>
  )
}
