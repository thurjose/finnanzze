import {
  ClipboardCheck,
  CreditCard,
  House,
  List,
  Plus,
  Settings,
  Tags,
  Wallet,
  type LucideIcon,
} from 'lucide-react'
import { Suspense, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { NavLink, Outlet, useMatch } from 'react-router'
import { NoticesButton } from '@/features/notifications/NoticesButton'
import { QuickPanel } from '@/features/transactions/QuickPanel'
import { usePreferences } from '@/features/settings/preferences'
import { Button } from './ui/button'
import { Skeleton } from './ui/skeleton'

/** The page frame: a bar at the bottom on the phone, and a menu on the left on larger screens (D-026). */
export function AppShell() {
  const { t } = useTranslation()
  const [isQuickPanelOpen, setIsQuickPanelOpen] = useState(false)
  // The home screen has two columns on large screens, so it needs more room than the lists
  const isHome = useMatch('/') !== null
  usePreferences()

  return (
    <div className="md:grid md:grid-cols-[15rem_minmax(0,1fr)]">
      <nav
        aria-label={t('nav.label')}
        className="bg-card fixed inset-x-0 bottom-0 z-10 grid grid-cols-5 items-center border-t px-2 pt-1 pb-[max(0.25rem,env(safe-area-inset-bottom))] md:sticky md:top-0 md:flex md:h-dvh md:flex-col md:items-stretch md:gap-1 md:border-t-0 md:border-r md:p-4"
      >
        <div className="order-first mb-4 hidden items-center justify-between md:flex">
          <Logo />
          <NoticesButton />
        </div>
        <NavItem to="/" icon={House} label={t('home.title')} />
        <NavItem
          to="/transactions"
          icon={List}
          label={t('transactions.title')}
        />
        {/* On the phone the review opens from the card on the home screen, as the bar is full (D-114) */}
        <NavItem
          to="/review"
          icon={ClipboardCheck}
          label={t('review.title')}
          desktopOnly
        />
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
      {/* On the phone the bar at the bottom has no room for the bell, so it goes on top */}
      <header className="flex items-center justify-between px-4 pt-3 md:hidden">
        <Logo />
        <NoticesButton />
      </header>
      <main
        className={`mx-auto w-full p-4 pb-28 md:p-8 ${isHome ? 'max-w-6xl' : 'max-w-3xl'}`}
      >
        {/* Each screen is downloaded when it is first opened */}
        <Suspense
          fallback={
            <div role="status" aria-label={t('common.loading')}>
              <Skeleton className="h-72" />
            </div>
          }
        >
          <Outlet />
        </Suspense>
      </main>
      {isQuickPanelOpen && (
        <QuickPanel onClose={() => setIsQuickPanelOpen(false)} />
      )}
    </div>
  )
}

function Logo() {
  return (
    <p className="font-display flex items-center gap-2 px-2 text-xl font-bold tracking-tight">
      <img src="/favicon.svg" alt="" className="size-7" />
      Finnanzze
    </p>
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
