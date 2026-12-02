import { LogOut, Plus } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { errorKey } from './api/client'
import { Button } from './components/ui/button'
import { LoginPage } from './features/auth/LoginPage'
import { useLogout, useSession } from './features/auth/session'
import { SetupPage } from './features/auth/SetupPage'
import { QuickPanel } from './features/transactions/QuickPanel'
import { TransactionsPage } from './features/transactions/TransactionsPage'

export function App() {
  const { t } = useTranslation()
  const session = useSession()
  const logout = useLogout()
  const [isQuickPanelOpen, setIsQuickPanelOpen] = useState(false)

  if (session.isPending) {
    return <div role="status" aria-label={t('common.loading')} />
  }

  if (session.isError) {
    return (
      <main className="grid min-h-dvh place-content-center justify-items-center gap-4 p-4">
        <p role="alert">{t(errorKey(session.error))}</p>
        <Button onClick={() => void session.refetch()}>
          {t('common.retry')}
        </Button>
      </main>
    )
  }

  if (session.data.needsSetup) {
    return <SetupPage />
  }

  if (!session.data.isSignedIn) {
    return <LoginPage />
  }

  return (
    <div className="mx-auto max-w-3xl p-4">
      <header className="mb-6 flex items-center justify-between">
        <p className="font-display flex items-center gap-2 text-xl font-bold tracking-tight">
          <img src="/favicon.svg" alt="" className="size-7" />
          Finnanzze
        </p>
        <Button
          variant="ghost"
          disabled={logout.isPending}
          onClick={() => logout.mutate()}
        >
          <LogOut />
          {t('logout.submit')}
        </Button>
      </header>
      <main className="pb-20">
        <TransactionsPage />
      </main>
      <Button
        className="fixed right-4 bottom-[max(1rem,env(safe-area-inset-bottom))] size-14 rounded-2xl shadow-lg sm:right-8 sm:bottom-8 [&_svg]:size-6!"
        aria-label={t('quick.title')}
        onClick={() => setIsQuickPanelOpen(true)}
      >
        <Plus />
      </Button>
      {isQuickPanelOpen && (
        <QuickPanel onClose={() => setIsQuickPanelOpen(false)} />
      )}
    </div>
  )
}
