import { Check, ListFilter, LogOut, Tags, Wallet } from 'lucide-react'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { errorKey } from '@/api/client'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { useLogout } from '@/features/auth/session'
import { NotificationSection } from '@/features/notifications/NotificationSection'
import { BankSection } from '@/features/sync/BankSection'
import { useChangePreferences, usePreferences } from './preferences'
import { SecuritySection } from './SecuritySection'

const themes = ['auto', 'light', 'dark'] as const
const colors = [
  'indigo',
  'blue',
  'teal',
  'slate',
  'violet',
  'plum',
  'graphite',
] as const
const languages = ['auto', 'portuguese', 'english'] as const

export function SettingsPage() {
  const { t } = useTranslation()
  const preferences = usePreferences()
  const { change, error: saveError } = useChangePreferences()
  const logout = useLogout()

  if (preferences.isError) {
    return (
      <p role="alert" className="text-destructive">
        {t(errorKey(preferences.error))}
      </p>
    )
  }

  if (preferences.isPending) {
    return (
      <div
        role="status"
        aria-label={t('common.loading')}
        className="grid gap-4"
      >
        <Skeleton className="h-48" />
        <Skeleton className="h-64" />
      </div>
    )
  }

  const current = preferences.data

  return (
    <>
      <h1 className="mb-4 text-2xl">{t('settings.title')}</h1>
      <div className="grid gap-4">
        <div className="grid grid-cols-2 gap-3 md:hidden">
          <Button asChild variant="outline" size="lg">
            <Link to="/accounts">
              <Wallet />
              {t('accounts.title')}
            </Link>
          </Button>
          <Button asChild variant="outline" size="lg">
            <Link to="/categories">
              <Tags />
              {t('categories.title')}
            </Link>
          </Button>
        </div>
        {saveError && (
          <p role="alert" className="text-destructive text-sm">
            {t(errorKey(saveError))}
          </p>
        )}

        <Section title={t('settings.theme')} hint={t('settings.themeHint')}>
          <div className="grid grid-cols-3 gap-3">
            {themes.map((theme) => (
              <label
                key={theme}
                className="group grid justify-items-center gap-2 text-sm font-medium"
              >
                <input
                  type="radio"
                  name="theme"
                  className="peer sr-only"
                  checked={current.theme === theme}
                  onChange={() => change({ theme })}
                />
                <ThemePreview theme={theme} />
                {t(`settings.theme.${theme}`)}
              </label>
            ))}
          </div>
        </Section>

        <Section title={t('settings.color')} hint={t('settings.colorHint')}>
          <div className="grid grid-cols-4 gap-2 sm:grid-cols-7">
            {colors.map((color) => (
              <label
                key={color}
                data-brand={color}
                className="has-checked:border-primary has-checked:bg-accent has-focus-visible:ring-ring grid justify-items-center gap-1.5 rounded-xl border border-transparent px-1 py-2 text-xs has-focus-visible:ring-2"
              >
                <input
                  type="radio"
                  name="color"
                  className="peer sr-only"
                  checked={current.color === color}
                  onChange={() => change({ color })}
                />
                <span className="text-primary-foreground grid size-8 place-items-center rounded-full bg-(--brand-light) dark:bg-(--brand-dark) [&_svg]:size-4 peer-not-checked:[&_svg]:hidden">
                  <Check />
                </span>
                {t(`settings.color.${color}`)}
              </label>
            ))}
          </div>
        </Section>

        <Section
          title={t('settings.language')}
          hint={t('settings.languageHint')}
        >
          <div className="bg-muted grid grid-cols-3 gap-1 rounded-lg p-1">
            {languages.map((language) => (
              <label
                key={language}
                className="has-checked:bg-card has-focus-visible:ring-ring rounded-md py-2 text-center text-sm font-medium has-checked:shadow-sm has-focus-visible:ring-2"
              >
                <input
                  type="radio"
                  name="language"
                  className="sr-only"
                  checked={current.language === language}
                  onChange={() => change({ language })}
                />
                {t(`settings.language.${language}`)}
              </label>
            ))}
          </div>
        </Section>

        <BankSection />

        {/* On every screen size, as the rules are not in the menu (D-114) */}
        <Button asChild variant="outline" size="lg">
          <Link to="/rules">
            <ListFilter />
            {t('rules.open')}
          </Link>
        </Button>

        <NotificationSection />

        <SecuritySection />

        <Button
          variant="outline"
          size="lg"
          disabled={logout.isPending}
          onClick={() => logout.mutate()}
        >
          <LogOut />
          {t('logout.submit')}
        </Button>
      </div>
    </>
  )
}

function Section({
  title,
  hint,
  children,
}: {
  title: string
  hint: string
  children: ReactNode
}) {
  return (
    <fieldset className="bg-card min-w-0 rounded-xl border p-4">
      <legend className="float-left mb-1 w-full font-semibold">{title}</legend>
      <p className="text-muted-foreground clear-both mb-4 text-sm">{hint}</p>
      {children}
    </fieldset>
  )
}

/** A small page in each theme. The automatic one is split in half. */
function ThemePreview({ theme }: { theme: (typeof themes)[number] }) {
  return (
    <span
      aria-hidden
      className="peer-checked:border-primary peer-focus-visible:ring-ring relative block aspect-4/3 w-full max-w-36 overflow-hidden rounded-lg border-2 peer-focus-visible:ring-2"
    >
      {theme !== 'dark' && (
        <MiniPage className="bg-[#f4f5f8] text-[#d9dce3] [--bar:var(--brand-light)]" />
      )}
      {theme !== 'light' && (
        <MiniPage
          className={`bg-[#0d1015] text-[#2a303a] [--bar:var(--brand-dark)] ${theme === 'auto' ? '[clip-path:polygon(100%_0,100%_100%,0_100%)]' : ''}`}
        />
      )}
    </span>
  )
}

function MiniPage({ className }: { className: string }) {
  return (
    <span
      className={`absolute inset-0 grid content-start gap-1.5 p-2 ${className}`}
    >
      <span className="h-5 rounded bg-(--bar)" />
      <span className="h-1.5 rounded bg-current" />
      <span className="h-1.5 w-2/3 rounded bg-current" />
    </span>
  )
}
