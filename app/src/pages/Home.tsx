import Navbar from '@/sections/Navbar'
import Hero from '@/sections/Hero'
import Features from '@/sections/Features'
import Showcase from '@/sections/Showcase'
import Download from '@/sections/Download'
import PrivacySection from '@/sections/PrivacySection'
import Footer from '@/sections/Footer'

export default function Home() {
  return (
    <div className="min-h-dvh">
      <Navbar />
      <main>
        <Hero />
        <Features />
        <Showcase />
        <Download />
        <PrivacySection />
      </main>
      <Footer />
    </div>
  )
}
