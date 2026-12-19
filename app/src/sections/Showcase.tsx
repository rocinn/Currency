import { useCallback, useEffect, useRef, useState } from 'react'
import { ChevronLeft, ChevronRight } from 'lucide-react'
import { Carousel, CarouselContent, CarouselItem, type CarouselApi } from '@/components/ui/carousel'
import { useReveal } from '@/hooks/useReveal'

const SHOTS = [
  {
    label: '等值换算 · 中文',
    src: '/images/Snipaste_2026-12-16_22-28-23.png',
    caption: '人民币为基准，美元、日元、英镑等随行实时换算',
  },
  {
    label: '折算比价 · 中文',
    src: '/images/Snipaste_2026-12-16_22-30-35.png',
    caption: '多国价格折算回人民币，自动标出最省的一行',
  },
  {
    label: 'Compare · English',
    src: '/images/Snipaste_2026-12-16_22-36-18.png',
    caption: '界面语言跟随系统，也可在应用内手动切换',
  },
  {
    label: 'Equivalent · English',
    src: '/images/Snipaste_2026-12-16_22-36-28.png',
    caption: '等值换算英文界面，来源与免责声明常驻底部',
  },
]

/** 自动轮换间隔（毫秒），悬停/聚焦时暂停 */
const AUTOPLAY_MS = 4000

export default function Showcase() {
  const ref = useReveal<HTMLDivElement>()
  const [api, setApi] = useState<CarouselApi>()
  const [current, setCurrent] = useState(0)
  const [paused, setPaused] = useState(false)
  const hovered = useRef(false)

  const scrollPrev = useCallback(() => api?.scrollPrev(), [api])
  const scrollNext = useCallback(() => api?.scrollNext(), [api])

  // 自动左右轮换；悬停、聚焦或系统要求减少动态时暂停
  useEffect(() => {
    if (!api) return
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) return
    const timer = setInterval(() => {
      if (!hovered.current) api.scrollNext()
    }, AUTOPLAY_MS)
    return () => clearInterval(timer)
  }, [api])

  useEffect(() => {
    if (!api) return
    const onSelect = () => setCurrent(api.selectedScrollSnap())
    onSelect()
    api.on('select', onSelect)
    return () => {
      api.off('select', onSelect)
    }
  }, [api])

  return (
    <section id="showcase" className="scroll-mt-20 border-t border-border py-20 lg:py-28">
      <div className="mx-auto max-w-6xl px-4 sm:px-6">
        <div ref={ref} className="reveal max-w-2xl">
          <h2 className="font-display text-3xl font-bold tracking-tight sm:text-4xl">界面一览</h2>
          <p className="mt-4 text-base leading-relaxed text-muted-foreground sm:text-lg">
            截图来自真实运行中的 v0.0.3。浅色主题、Semi Design 风格，币种代码、名称与符号一目了然。
          </p>
        </div>

        <div
          className="reveal is-visible relative mx-auto mt-10 max-w-md"
          onMouseEnter={() => {
            hovered.current = true
            setPaused(true)
          }}
          onMouseLeave={() => {
            hovered.current = false
            setPaused(false)
          }}
          onFocus={() => {
            hovered.current = true
            setPaused(true)
          }}
          onBlur={() => {
            hovered.current = false
            setPaused(false)
          }}
        >
          <Carousel
            setApi={setApi}
            opts={{ loop: true, align: 'center' }}
            className="w-full"
            aria-label="应用界面截图轮播"
            aria-roledescription="carousel"
          >
            <CarouselContent>
              {SHOTS.map((s, i) => (
                <CarouselItem key={s.label}>
                  <figure>
                    <div className="overflow-hidden rounded-xl border border-border bg-card shadow-fluent-window">
                      <img
                        src={s.src}
                        alt={`Currency ${s.label} 界面截图`}
                        loading={i === 0 ? 'eager' : 'lazy'}
                        draggable={false}
                        className="block w-full object-cover object-top"
                      />
                    </div>
                  </figure>
                </CarouselItem>
              ))}
            </CarouselContent>
          </Carousel>

          {/* 左右切换 */}
          <button
            type="button"
            onClick={(e) => {
              scrollPrev()
              // 鼠标点击不残留焦点，避免一直触发聚焦暂停；键盘回车保持聚焦暂停
              if (e.detail !== 0) e.currentTarget.blur()
            }}
            aria-label="上一张截图"
            className="absolute -left-3 top-1/2 z-10 inline-flex h-10 w-10 -translate-y-1/2 cursor-pointer items-center justify-center rounded-full border border-border bg-card text-foreground shadow-fluent-raise transition-all hover:bg-secondary active:scale-95 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring sm:-left-5"
          >
            <ChevronLeft className="h-5 w-5" aria-hidden />
          </button>
          <button
            type="button"
            onClick={(e) => {
              scrollNext()
              if (e.detail !== 0) e.currentTarget.blur()
            }}
            aria-label="下一张截图"
            className="absolute -right-3 top-1/2 z-10 inline-flex h-10 w-10 -translate-y-1/2 cursor-pointer items-center justify-center rounded-full border border-border bg-card text-foreground shadow-fluent-raise transition-all hover:bg-secondary active:scale-95 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring sm:-right-5"
          >
            <ChevronRight className="h-5 w-5" aria-hidden />
          </button>

          {/* 说明文字 + 进度指示 */}
          <figcaption className="mt-4 text-center">
            <p className="text-sm text-muted-foreground" aria-live="polite">
              {SHOTS[current].caption}
            </p>
            <p className="mt-3 flex items-center justify-center gap-1.5" aria-hidden>
              {SHOTS.map((s, i) => (
                <span
                  key={s.label}
                  className={`h-1.5 rounded-full transition-all duration-300 ${
                    i === current ? 'w-5 bg-primary' : 'w-1.5 bg-border'
                  }`}
                />
              ))}
            </p>
            <p className="sr-only">
              第 {current + 1} 张，共 {SHOTS.length} 张：{SHOTS[current].label}
              {paused ? '（自动轮换已暂停）' : ''}
            </p>
          </figcaption>
        </div>
      </div>
    </section>
  )
}
