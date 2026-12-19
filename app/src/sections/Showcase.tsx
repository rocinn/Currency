import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import { useReveal } from '@/hooks/useReveal'

const SHOTS = [
  {
    value: 'equivalent-cn',
    label: '等值换算 · 中文',
    src: '/images/Snipaste_2026-12-16_22-28-23.png',
    caption: '人民币为基准，美元、日元、英镑等随行实时换算',
  },
  {
    value: 'compare-cn',
    label: '折算比价 · 中文',
    src: '/images/Snipaste_2026-12-16_22-30-35.png',
    caption: '多国价格折算回人民币，自动标出最省的一行',
  },
  {
    value: 'compare-en',
    label: 'Compare · English',
    src: '/images/Snipaste_2026-12-16_22-36-18.png',
    caption: '界面语言跟随系统，也可在应用内手动切换',
  },
  {
    value: 'equivalent-en',
    label: 'Equivalent · English',
    src: '/images/Snipaste_2026-12-16_22-36-28.png',
    caption: '等值换算英文界面，来源与免责声明常驻底部',
  },
]

export default function Showcase() {
  const ref = useReveal<HTMLDivElement>()

  return (
    <section id="showcase" className="scroll-mt-20 border-t border-border py-20 lg:py-28">
      <div className="mx-auto max-w-6xl px-4 sm:px-6">
        <div ref={ref} className="reveal max-w-2xl">
          <h2 className="font-display text-3xl font-bold tracking-tight sm:text-4xl">界面一览</h2>
          <p className="mt-4 text-base leading-relaxed text-muted-foreground sm:text-lg">
            截图来自真实运行中的 v0.0.3。浅色主题、Semi Design 风格，币种代码、名称与符号一目了然。
          </p>
        </div>

        <Tabs defaultValue="equivalent-cn" className="mt-10">
          <TabsList className="flex h-auto flex-wrap justify-start gap-0.5 rounded-lg bg-secondary p-1">
            {SHOTS.map((s) => (
              <TabsTrigger
                key={s.value}
                value={s.value}
                className="cursor-pointer rounded-md data-[state=active]:bg-card data-[state=active]:shadow-fluent-card"
              >
                {s.label}
              </TabsTrigger>
            ))}
          </TabsList>
          {SHOTS.map((s) => (
            <TabsContent key={s.value} value={s.value} className="mt-8">
              <figure className="mx-auto max-w-md">
                <div className="overflow-hidden rounded-xl border border-border bg-card shadow-fluent-window">
                  <img
                    src={s.src}
                    alt={`Currency ${s.label} 界面截图`}
                    loading="lazy"
                    className="block w-full object-cover object-top"
                  />
                </div>
                <figcaption className="mt-4 text-center text-sm text-muted-foreground">{s.caption}</figcaption>
              </figure>
            </TabsContent>
          ))}
        </Tabs>
      </div>
    </section>
  )
}
