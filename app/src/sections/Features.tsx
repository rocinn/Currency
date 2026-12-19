import { ArrowLeftRight, Calculator, Globe2, ListOrdered, MonitorSmartphone, Search, type LucideIcon } from 'lucide-react'
import { useReveal } from '@/hooks/useReveal'

const FEATURES = [
  {
    icon: Calculator,
    title: '等值换算',
    desc: '任意一行输入金额即成为基准，其余行在 50 毫秒内完成换算，每行同时显示对基准的实时汇率。',
  },
  {
    icon: ArrowLeftRight,
    title: '折算比价',
    desc: '海淘比价场景专用：把同一商品的多国价格折算到同一个目标币种，自动高亮最划算的一行。',
  },
  {
    icon: Search,
    title: '七种方式搜币种',
    desc: '代码、中文名、英文名、全拼、拼音首字母都能搜——输入「日」「JPY」「yen」「riyuan」「ry」都能找到日元。',
  },
  {
    icon: Globe2,
    title: '166 种法币目录',
    desc: '名称取自 Unicode CLDR 中英文对照，符号取自维基百科。主源 ExchangeRate-API，备用 currency-api，失败自动切换。',
  },
  {
    icon: MonitorSmartphone,
    title: '跟随系统',
    desc: '中英文界面跟随系统语言，浅色深色主题跟随系统外观，应用内也可以随时手动切换。',
  },
  {
    icon: ListOrdered,
    title: '排序与记忆',
    desc: '拖拽手柄调整列表顺序；币种列表、顺序、基准与金额重启后原样保留。刷新失败保留旧数据并给出重试入口。',
  },
]

export default function Features() {
  const ref = useReveal<HTMLDivElement>()

  return (
    <section id="features" className="scroll-mt-20 border-t border-border bg-card py-20 lg:py-28">
      <div className="mx-auto max-w-6xl px-4 sm:px-6">
        <div ref={ref} className="reveal max-w-2xl">
          <h2 className="font-display text-3xl font-bold tracking-tight sm:text-4xl">为「看一眼汇率」而生</h2>
          <p className="mt-4 text-base leading-relaxed text-muted-foreground sm:text-lg">
            没有理财大盘的喧嚣，只把你关心的几个币种放在一张表里。输入即换算，关掉就忘记——下次打开，一切还在。
          </p>
        </div>

        <div className="mt-12 grid gap-4 sm:grid-cols-2 lg:grid-cols-3 lg:gap-5">
          {FEATURES.map((f, i) => (
            <FeatureCard key={f.title} icon={f.icon} title={f.title} desc={f.desc} index={i} />
          ))}
        </div>
      </div>
    </section>
  )
}

function FeatureCard({
  icon: Icon,
  title,
  desc,
  index,
}: {
  icon: LucideIcon
  title: string
  desc: string
  index: number
}) {
  const ref = useReveal<HTMLDivElement>(0.1)
  return (
    <div
      ref={ref}
      className="reveal group rounded-xl border border-border bg-card p-6 shadow-fluent-card transition-all duration-200 hover:-translate-y-0.5 hover:border-primary/50 hover:shadow-fluent-raise"
      style={{ transitionDelay: `${(index % 3) * 50}ms` }}
    >
      <div className="inline-flex h-10 w-10 items-center justify-center rounded-lg bg-accent text-accent-foreground transition-colors">
        <Icon className="h-5 w-5" aria-hidden />
      </div>
      <h3 className="mt-5 font-display text-lg font-bold">{title}</h3>
      <p className="mt-2.5 text-sm leading-relaxed text-muted-foreground">{desc}</p>
    </div>
  )
}
