import { lazy } from 'react'
import { useTranslation } from 'react-i18next'
import { Navigate, Route, Routes, useMatch } from 'react-router'
import { errorKey } from './api/client'
import { AppShell } from './components/AppShell'
import { Button } from './components/ui/button'
import { LoginPage } from './features/auth/LoginPage'
import { ResetPasswordPage } from './features/auth/ResetPasswordPage'
import { useSession } from './features/auth/session'
import { SetupPage } from './features/auth/SetupPage'

// Each screen becomes its own file in the build, downloaded when it is first opened
const HomePage = lazy(() =>
  import('./features/home/HomePage').then((module) => ({
    default: module.HomePage,
  })),
)
const TransactionsPage = lazy(() =>
  import('./features/transactions/TransactionsPage').then((module) => ({
    default: module.TransactionsPage,
  })),
)
const AccountsPage = lazy(() =>
  import('./features/accounts/AccountsPage').then((module) => ({
    default: module.AccountsPage,
  })),
)
const CardsPage = lazy(() =>
  import('./features/cards/CardsPage').then((module) => ({
    default: module.CardsPage,
  })),
)
const CategoriesPage = lazy(() =>
  import('./features/categories/CategoriesPage').then((module) => ({
    default: module.CategoriesPage,
  })),
)
const ReviewPage = lazy(() =>
  import('./features/review/ReviewPage').then((module) => ({
    default: module.ReviewPage,
  })),
)
const RulesPage = lazy(() =>
  import('./features/rules/RulesPage').then((module) => ({
    default: module.RulesPage,
  })),
)
const SettingsPage = lazy(() =>
  import('./features/settings/SettingsPage').then((module) => ({
    default: module.SettingsPage,
  })),
)

export function App() {
  const { t } = useTranslation()
  const session = useSession()
  // The link of the email works whether or not this browser has a session
  const isPasswordReset = useMatch('/reset-password') !== null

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

  if (isPasswordReset) {
    return <ResetPasswordPage />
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
        <Route index element={<HomePage />} />
        <Route path="transactions" element={<TransactionsPage />} />
        <Route path="accounts" element={<AccountsPage />} />
        <Route path="cards" element={<CardsPage />} />
        <Route path="categories" element={<CategoriesPage />} />
        <Route path="review" element={<ReviewPage />} />
        <Route path="rules" element={<RulesPage />} />
        <Route path="settings" element={<SettingsPage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  )
}
