import { ExternalLink, ShieldCheck } from 'lucide-react'
import { useReveal } from '@/hooks/useReveal'
import { LICENSE_URL, PRIVACY_URL, RATES_ATTRIBUTION_URL, REPO_URL } from '@/config'

const CREDITS = [
  { name: 'Avalonia', role: '跨平台 .NET UI 框架', license: 'MIT', href: 'https://github.com/AvaloniaUI/Avalonia' },
  { name: 'Semi.Avalonia', role: 'Semi Design 主题', license: 'MIT', href: 'https://github.com/irihitech/Semi.Avalonia' },
  { name: 'Ursa', role: 'Avalonia 控件库', license: 'MIT', href: 'https://github.com/irihitech/Ursa.Avalonia' },
  { name: 'CommunityToolkit.Mvvm', role: 'MVVM 源生成器', license: 'MIT', href: 'https://github.com/CommunityToolkit/dotnet' },
  { name: '.NET', role: '运行时（自包含随包分发）', license: 'MIT', href: 'https://github.com/dotnet/runtime' },
  { name: 'xUnit.net v3', role: '单元测试框架', license: 'Apache-2.0', href: 'https://github.com/xunit/xunit' },
  { name: 'ExchangeRate-API', role: '主汇率来源（需署名）', license: '服务条款', href: RATES_ATTRIBUTION_URL },
  { name: 'currency-api', role: '备用汇率来源', license: 'CC0 1.0', href: 'https://github.com/fawazahmed0/exchange-api' },
  { name: 'Unicode CLDR', role: '币种中英文名称', license: 'Unicode-3.0', href: 'https://cldr.unicode.org' },
]

export default function PrivacySection() {
  const ref = useReveal<HTMLDivElement>()

  return (
    <section id="privacy" className="scroll-mt-20 border-t border-border py-20 lg:py-28">
      <div className="mx-auto max-w-6xl px-4 sm:px-6">
        <div ref={ref} className="reveal max-w-2xl">
          <h2 className="font-display text-3xl font-bold tracking-tight sm:text-4xl">隐私与开源</h2>
          <p className="mt-4 text-base leading-relaxed text-muted-foreground sm:text-lg">
            小工具也值得被认真对待：你的数据留在你的设备上，代码摊开在所有人面前。
          </p>
        </div>

        <div className="mt-12 grid gap-5 lg:grid-cols-[0.9fr_1.1fr]">
          {/* 隐私 */}
          <div className="rounded-xl border border-border bg-card p-6 sm:p-8">
            <div className="flex items-center gap-3">
              <div className="inline-flex h-11 w-11 items-center justify-center rounded-lg bg-accent text-accent-foreground">
                <ShieldCheck className="h-5 w-5" aria-hidden />
              </div>
              <h3 className="font-display text-xl font-bold">隐私优先</h3>
            </div>
            <ul className="mt-5 space-y-3.5 text-sm leading-relaxed text-muted-foreground">
              <li className="flex gap-2.5">
                <span className="mt-2 h-1.5 w-1.5 shrink-0 rounded-full bg-primary" aria-hidden />
                应用从你的设备直连汇率源，不经过任何中转服务器。
              </li>
              <li className="flex gap-2.5">
                <span className="mt-2 h-1.5 w-1.5 shrink-0 rounded-full bg-primary" aria-hidden />
                没有账号体系，不采集、不上传任何使用数据，界面里没有广告和追踪器。
              </li>
              <li className="flex gap-2.5">
                <span className="mt-2 h-1.5 w-1.5 shrink-0 rounded-full bg-primary" aria-hidden />
                币种列表、顺序与金额只保存在本机状态文件，卸载即消失。
              </li>
              <li className="flex gap-2.5">
                <span className="mt-2 h-1.5 w-1.5 shrink-0 rounded-full bg-primary" aria-hidden />
                发布包内附纯文本隐私政策，随包可查阅。
              </li>
            </ul>
            <a
              href={PRIVACY_URL}
              target="_blank"
              rel="noreferrer"
              className="mt-6 inline-flex h-10 items-center gap-1.5 rounded-lg border border-primary/50 px-4 text-sm font-semibold text-primary transition-colors hover:bg-accent focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2"
            >
              阅读完整隐私政策
              <ExternalLink className="h-3.5 w-3.5" aria-hidden />
            </a>
          </div>

          {/* 开源致谢 */}
          <div className="rounded-xl border border-border bg-card p-6 sm:p-8">
            <h3 className="font-display text-xl font-bold">开源与致谢</h3>
            <p className="mt-3 text-sm leading-relaxed text-muted-foreground">
              Currency 以 MIT 许可证发布，源码、构建脚本与设计文档全部公开在{' '}
              <a
                href={REPO_URL}
                target="_blank"
                rel="noreferrer"
                className="font-medium text-primary underline-offset-4 transition-colors hover:text-accent-foreground hover:underline"
              >
                GitHub
              </a>
              ，欢迎提 Issue 和 PR。感谢以下项目与数据源的贡献者：
            </p>
            <ul className="mt-5 divide-y divide-border">
              {CREDITS.map((c) => (
                <li key={c.name} className="flex items-baseline gap-3 py-2.5">
                  <a
                    href={c.href}
                    target="_blank"
                    rel="noreferrer"
                    className="w-40 shrink-0 truncate font-mono-num text-sm font-semibold text-foreground underline-offset-4 transition-colors hover:text-primary hover:underline"
                  >
                    {c.name}
                  </a>
                  <span className="min-w-0 flex-1 truncate text-sm text-muted-foreground">{c.role}</span>
                  <span className="shrink-0 rounded bg-secondary px-1.5 py-0.5 font-mono-num text-xs text-muted-foreground">
                    {c.license}
                  </span>
                </li>
              ))}
            </ul>
            <a
              href={LICENSE_URL}
              target="_blank"
              rel="noreferrer"
              className="mt-5 inline-flex h-10 items-center gap-1.5 rounded-lg border border-primary/50 px-4 text-sm font-semibold text-primary transition-colors hover:bg-accent focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2"
            >
              MIT 许可证全文
              <ExternalLink className="h-3.5 w-3.5" aria-hidden />
            </a>
          </div>
        </div>
      </div>
    </section>
  )
}
