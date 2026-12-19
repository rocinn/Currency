import { Github } from 'lucide-react'
import { LICENSE_URL, PRIVACY_URL, RELEASES_ALL_URL, REPO_URL } from '@/config'

export default function Footer() {
  return (
    <footer className="border-t border-border bg-card">
      <div className="mx-auto flex max-w-6xl flex-col items-center gap-5 px-4 py-10 sm:px-6 md:flex-row md:justify-between">
        <div className="flex items-center gap-2.5">
          <img src="/images/icon.png" alt="" className="h-7 w-7 rounded-md" />
          <div className="text-sm">
            <span className="font-display font-bold">Currency</span>
            <span className="ml-2 text-muted-foreground">免费开源的桌面汇率换算工具</span>
          </div>
        </div>

        <nav className="flex flex-wrap items-center justify-center gap-x-5 gap-y-2 text-sm text-muted-foreground" aria-label="页脚导航">
          <a
            href={REPO_URL}
            target="_blank"
            rel="noreferrer"
            className="inline-flex items-center gap-1.5 transition-colors hover:text-foreground"
          >
            <Github className="h-3.5 w-3.5" aria-hidden />
            GitHub
          </a>
          <a href={RELEASES_ALL_URL} target="_blank" rel="noreferrer" className="transition-colors hover:text-foreground">
            历史版本
          </a>
          <a href={PRIVACY_URL} target="_blank" rel="noreferrer" className="transition-colors hover:text-foreground">
            隐私政策
          </a>
          <a href={LICENSE_URL} target="_blank" rel="noreferrer" className="transition-colors hover:text-foreground">
            MIT 许可证
          </a>
        </nav>

        <p className="text-xs text-muted-foreground">© 2026 Currency 贡献者 · 汇率数据仅供参考</p>
      </div>
    </footer>
  )
}
