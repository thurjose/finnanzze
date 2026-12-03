import {
  CreditCard,
  List,
  Plus,
  Settings,
  Tags,
  Wallet,
  type LucideIcon,
} from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { NavLink, Outlet } from 'react-router'
import { QuickPanel } from '@/features/transactions/QuickPanel'
import { usePreferences } from '@/features/settings/preferences'
import { Button } from './ui/button'

/** The page frame: a bar at the bottom on the phone, and a menu on the left on larger screens (D-026). */
export function AppShell() {
  const { t } = useTranslation()
  const [isQuickPanelOpen, setIsQuickPanelOpen] = useState(false)
  usePreferences()

  return (
    <div className="md:grid md:grid-cols-[15rem_minmax(0,1fr)]">
      <nav
        aria-label={t('nav.label')}
        className="bg-card fixed inset-x-0 bottom-0 z-10 grid grid-cols-4 items-center border-t px-2 pt-1 pb-[max(0.25rem,env(safe-area-inset-bottom))] md:sticky md:top-0 md:flex md:h-dvh md:flex-col md:items-stretch md:gap-1 md:border-t-0 md:border-r md:p-4"
      >
        <p className="font-display order-first mb-4 hidden items-center gap-2 px-2 text-xl font-bold tracking-tight md:flex">
          <img src="/favicon.svg" alt="" className="size-7" />
          Finnanzze
        </p>
        <NavItem to="/" icon={List} label={t('transactions.title')} />
        <Button
          className="mx-auto size-12 rounded-2xl md:-order-1 md:mx-0 md:mb-2 md:h-10 md:w-full md:rounded-lg"
          onClick={() => setIsQuickPanelOpen(true)}
        >
          <Plus className="size-6 md:size-4" />
          <span className="sr-only md:not-sr-only">{t('quick.title')}</span>
        </Button>
        <NavItem to="/cards" icon={CreditCard} label={t('cards.title')} />
        {/* On the phone these two are inside the settings page, as the bar has no room for everything */}
        <NavItem
          to="/accounts"
          icon={Wallet}
          label={t('accounts.title')}
          desktopOnly
        />
        <NavItem
          to="/categories"
          icon={Tags}
          label={t('categories.title')}
          desktopOnly
        />
        <NavItem to="/settings" icon={Settings} label={t('settings.title')} />
      </nav>
      <main className="mx-auto w-full max-w-3xl p-4 pb-28 md:p-8">
        <Outlet />
      </main>
      {isQuickPanelOpen && (
        <QuickPanel onClose={() => setIsQuickPanelOpen(false)} />
      )}
    </div>
  )
}

interface NavItemProps {
  to: string
  icon: LucideIcon
  label: string
  desktopOnly?: boolean
}

function NavItem({ to, icon: Icon, label, desktopOnly }: NavItemProps) {
  return (
    <NavLink
      to={to}
      end
      className={`text-muted-foreground aria-[current=page]:text-accent-foreground md:aria-[current=page]:bg-accent flex-col items-center gap-0.5 rounded-lg py-2 text-xs font-medium md:flex md:flex-row md:gap-3 md:px-3 md:text-sm ${desktopOnly ? 'hidden' : 'flex'}`}
    >
      <Icon className="size-5 md:size-4" />
      {label}
    </NavLink>
  )
}
