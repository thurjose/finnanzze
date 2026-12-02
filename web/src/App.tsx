import { useTranslation } from 'react-i18next'
import { Navigate, Route, Routes } from 'react-router'
import { errorKey } from './api/client'
import { AppShell } from './components/AppShell'
import { Button } from './components/ui/button'
import { AccountsPage } from './features/accounts/AccountsPage'
import { LoginPage } from './features/auth/LoginPage'
import { useSession } from './features/auth/session'
import { SetupPage } from './features/auth/SetupPage'
import { CardsPage } from './features/cards/CardsPage'
import { CategoriesPage } from './features/categories/CategoriesPage'
import { SettingsPage } from './features/settings/SettingsPage'
import { TransactionsPage } from './features/transactions/TransactionsPage'

export function App() {
  const { t } = useTranslation()
  const session = useSession()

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
    <Routes>
      <Route element={<AppShell />}>
        <Route index element={<TransactionsPage />} />
        <Route path="accounts" element={<AccountsPage />} />
        <Route path="cards" element={<CardsPage />} />
        <Route path="categories" element={<CategoriesPage />} />
        <Route path="settings" element={<SettingsPage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  )
}
