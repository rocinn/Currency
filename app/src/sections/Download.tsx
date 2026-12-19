import { Download as DownloadIcon, Package, Store, type LucideIcon } from 'lucide-react'
import { useReveal } from '@/hooks/useReveal'
import { LATEST_VERSION, RELEASES_ALL_URL, RELEASES_URL } from '@/config'

const CHANNELS = [
  {
    icon: DownloadIcon,
    title: '安装程序',
    tag: '推荐',
    desc: `Currency-win-x64-${LATEST_VERSION.slice(1)}-setup.exe，向导式安装，自包含运行库，装完即用。`,
    href: RELEASES_URL,
    cta: '下载安装程序',
  },
  {
    icon: Package,
    title: '便携版 ZIP',
    tag: null,
    desc: `Currency-win-x64-${LATEST_VERSION.slice(1)}.zip，解压到任意目录直接运行，放 U 盘里带走也可以。`,
    href: RELEASES_URL,
    cta: '下载便携版',
  },
  {
    icon: Store,
    title: '微软商店',
    tag: null,
    desc: '同版本 MSIX 安装包已上传 Partner Center，商店审核通过后即可直接安装。',
    href: RELEASES_URL,
    cta: '前往 Releases 查看',
  },
]

export default function Download() {
  const ref = useReveal<HTMLDivElement>()

  return (
    <section id="download" className="scroll-mt-20 border-t border-border bg-card py-20 lg:py-28">
      <div className="mx-auto max-w-6xl px-4 sm:px-6">
        <div ref={ref} className="reveal max-w-2xl">
          <h2 className="font-display text-3xl font-bold tracking-tight sm:text-4xl">下载</h2>
          <p className="mt-4 text-base leading-relaxed text-muted-foreground sm:text-lg">
            面向 Windows 10 / 11（x64）。自包含发布，无需预装 .NET；免费，MIT 许可证，源码就在 GitHub 上。
          </p>
        </div>

        <div className="mt-12 grid gap-4 lg:grid-cols-3 lg:gap-5">
          {CHANNELS.map((c, i) => (
            <ChannelCard key={c.title} {...c} index={i} />
          ))}
        </div>

        <p className="mt-8 text-sm text-muted-foreground">
          当前最新版本 {LATEST_VERSION}。给仓库打一个 <code className="rounded bg-secondary px-1.5 py-0.5 font-mono-num text-xs">v*.*.*</code> 标签，
          CI 会自动产出全部安装包；历史版本见{' '}
          <a
            href={RELEASES_ALL_URL}
            target="_blank"
            rel="noreferrer"
            className="font-medium text-primary underline-offset-4 transition-colors hover:text-accent-foreground hover:underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring rounded-sm"
          >
            GitHub Releases
          </a>
          。
        </p>
      </div>
    </section>
  )
}

function ChannelCard({
  icon: Icon,
  title,
  tag,
  desc,
  href,
  cta,
  index,
}: {
  icon: LucideIcon
  title: string
  tag: string | null
  desc: string
  href: string
  cta: string
  index: number
}) {
  const ref = useReveal<HTMLDivElement>(0.1)
  return (
    <div
      ref={ref}
      className="reveal flex flex-col rounded-xl border border-border bg-background p-6 shadow-fluent-card transition-all duration-200 hover:-translate-y-0.5 hover:border-primary/50 hover:shadow-fluent-raise"
      style={{ transitionDelay: `${index * 50}ms` }}
    >
      <div className="flex items-center gap-3">
        <div className="inline-flex h-10 w-10 items-center justify-center rounded-lg bg-accent text-accent-foreground">
          <Icon className="h-5 w-5" aria-hidden />
        </div>
        <h3 className="font-display text-lg font-bold">{title}</h3>
        {tag && (
          <span className="rounded-full bg-primary px-2.5 py-0.5 text-xs font-semibold text-primary-foreground">
            {tag}
          </span>
        )}
      </div>
      <p className="mt-4 flex-1 text-sm leading-relaxed text-muted-foreground">{desc}</p>
      <a
        href={href}
        target="_blank"
        rel="noreferrer"
        className="mt-6 inline-flex h-10 items-center justify-center rounded-lg border border-primary/50 px-4 text-sm font-semibold text-primary transition-colors hover:bg-accent focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2"
      >
        {cta}
      </a>
    </div>
  )
}
