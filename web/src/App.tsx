import { LogOut } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { errorKey } from './api/client'
import { Button } from './components/ui/button'
import { LoginPage } from './features/auth/LoginPage'
import { useLogout, useSession } from './features/auth/session'
import { SetupPage } from './features/auth/SetupPage'
import { TransactionsPage } from './features/transactions/TransactionsPage'

export function App() {
  const { t } = useTranslation()
  const session = useSession()
  const logout = useLogout()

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
      <main>
        <TransactionsPage />
      </main>
    </div>
  )
}
