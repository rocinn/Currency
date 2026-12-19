import { ArrowDownToLine, Github } from 'lucide-react'
import LiveDemo from '@/components/LiveDemo'
import { useReveal } from '@/hooks/useReveal'
import { LATEST_VERSION, RELEASES_URL, REPO_URL } from '@/config'

export default function Hero() {
  const leftRef = useReveal<HTMLDivElement>()
  const rightRef = useReveal<HTMLDivElement>()

  return (
    <section id="top" className="relative overflow-hidden pt-14">
      {/* 背景：Fluent 蓝柔光 + 细网格 */}
      <div
        aria-hidden
        className="pointer-events-none absolute inset-0"
        style={{
          backgroundImage:
            'radial-gradient(56rem 28rem at 78% -10%, rgba(15,108,189,0.12), transparent 60%), radial-gradient(40rem 24rem at -10% 100%, rgba(15,108,189,0.07), transparent 60%)',
        }}
      />
      <div
        aria-hidden
        className="pointer-events-none absolute inset-0 opacity-40"
        style={{
          backgroundImage: 'radial-gradient(rgba(36,36,36,0.12) 1px, transparent 1px)',
          backgroundSize: '28px 28px',
          maskImage: 'linear-gradient(to bottom, black, transparent 70%)',
          WebkitMaskImage: 'linear-gradient(to bottom, black, transparent 70%)',
        }}
      />

      <div className="relative mx-auto grid max-w-6xl items-center gap-12 px-4 pb-20 pt-14 sm:px-6 lg:grid-cols-[1.05fr_0.95fr] lg:gap-16 lg:pb-28 lg:pt-24">
        <div ref={leftRef} className="reveal min-w-0">
          <p className="inline-flex items-center gap-2 rounded-full border border-border bg-card px-3.5 py-1.5 text-xs font-medium text-muted-foreground shadow-fluent-card">
            <span className="inline-block h-1.5 w-1.5 rounded-full bg-primary" aria-hidden />
            免费开源 · MIT 许可证 · Windows 桌面版 {LATEST_VERSION}
          </p>

          <h1 className="mt-6 font-display text-4xl font-semibold leading-[1.15] tracking-tight sm:text-5xl lg:text-[3.4rem]">
            汇率换算，
            <br />
            就该这么干脆。
          </h1>

          <p className="mt-6 max-w-xl text-base leading-relaxed text-muted-foreground sm:text-lg">
            维护一个币种列表，在任意一行输入金额，该行即刻成为基准，其余币种实时换算。
            166 种法币、中英双语、深浅色随系统——没有账号，没有广告，也没有遥测。
          </p>

          <div className="mt-8 flex flex-wrap items-center gap-3">
            <a
              href={RELEASES_URL}
              target="_blank"
              rel="noreferrer"
              className="inline-flex h-11 items-center gap-2 rounded-md bg-primary px-5 text-base font-medium text-primary-foreground shadow-[0_1px_3px_rgba(0,0,0,0.25)] transition-all hover:bg-accent-foreground active:scale-[0.98] focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2"
            >
              <ArrowDownToLine className="h-5 w-5" aria-hidden />
              下载最新版 {LATEST_VERSION}
            </a>
            <a
              href={REPO_URL}
              target="_blank"
              rel="noreferrer"
              className="inline-flex h-11 items-center gap-2 rounded-md border border-border bg-card px-5 text-base font-medium shadow-fluent-card transition-colors hover:bg-secondary active:scale-[0.98] focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2"
            >
              <Github className="h-5 w-5" aria-hidden />
              在 GitHub 查看源码
            </a>
          </div>

          <dl className="mt-10 grid max-w-md grid-cols-3 gap-4 border-t border-border pt-6">
            {[
              { k: '166 种', v: '法币实时汇率' },
              { k: '50ms 内', v: '全表联动换算' },
              { k: '0', v: '账号 / 广告 / 遥测' },
            ].map((s) => (
              <div key={s.v}>
                <dt className="font-mono-num text-xl font-semibold text-primary sm:text-2xl">{s.k}</dt>
                <dd className="mt-1 text-xs leading-snug text-muted-foreground sm:text-sm">{s.v}</dd>
              </div>
            ))}
          </dl>
        </div>

        <div ref={rightRef} className="reveal min-w-0 lg:justify-self-end">
          <LiveDemo />
          <p className="mt-3 text-center text-xs text-muted-foreground">
            上方演示直连与桌面版相同的汇率源，桌面版功能远不止这些
          </p>
        </div>
      </div>
    </section>
  )
}
