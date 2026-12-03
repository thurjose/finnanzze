import { useTranslation } from 'react-i18next'
import type { Schemas } from '@/api/client'
import { formatMoney } from '@/lib/format'

interface MonthSummaryProps {
  summary: Schemas['MonthSummaryResponse']
}

/** Balance of the month and the ruler: how much of what came in already went out, against how much of the month passed (D-021). */
export function MonthSummary({ summary }: MonthSummaryProps) {
  const { t, i18n } = useTranslation()
  const { income, expenses, previousExpenses } = summary
  // In UTC, so the time zone of the device cannot move the day
  const today = new Date(`${summary.today}T00:00:00Z`)
  const year = today.getUTCFullYear()
  const month = today.getUTCMonth() + 1
  const day = today.getUTCDate()
  const daysInMonth = new Date(Date.UTC(year, month, 0)).getUTCDate()
  const monthPassed = Math.round((day / daysInMonth) * 100)
  const spent = income > 0 ? Math.round((expenses / income) * 100) : null
  const change =
    previousExpenses > 0
      ? Math.round((expenses / previousExpenses - 1) * 100)
      : null
  const monthLabel = (offset: number) =>
    new Intl.DateTimeFormat(i18n.language, {
      month: 'long',
      timeZone: 'UTC',
    }).format(new Date(Date.UTC(year, month - 1 + offset, 1)))

  return (
    <section className="bg-primary text-primary-foreground grid gap-5 rounded-2xl p-5 md:grid-cols-2 md:p-6">
      <div>
        <h2 className="text-sm opacity-80">
          {t('home.balanceOf', { month: monthLabel(0) })}
        </h2>
        <p className="font-display text-4xl font-bold tabular-nums">
          {formatMoney(income - expenses)}
        </p>
        <dl className="mt-3 flex flex-wrap gap-x-5 gap-y-1 text-sm">
          <div className="flex gap-1.5">
            <dt className="opacity-80">{t('home.income')}</dt>
            <dd className="font-semibold tabular-nums">
              {formatMoney(income)}
            </dd>
          </div>
          <div className="flex gap-1.5">
            <dt className="opacity-80">{t('home.expenses')}</dt>
            <dd className="font-semibold tabular-nums">
              {formatMoney(expenses)}
            </dd>
          </div>
        </dl>
      </div>

      <div className="grid content-center gap-2 text-sm">
        {spent === null ? (
          <p>{t('home.noIncome')}</p>
        ) : (
          <>
            <div
              role="img"
              aria-label={t('home.ruler', { spent, passed: monthPassed })}
              className="relative h-2.5 rounded-full bg-current/20"
            >
              <div
                className="h-full rounded-full bg-current"
                style={{ width: `${Math.min(100, spent)}%` }}
              />
              <div
                className="absolute -top-1 h-4.5 w-0.5 rounded-full bg-current"
                style={{ left: `${monthPassed}%` }}
              />
            </div>
            <p>{t('home.ruler', { spent, passed: monthPassed })}</p>
          </>
        )}
        {change !== null && change !== 0 && (
          <p className="opacity-80">
            {t(change < 0 ? 'home.lessThan' : 'home.moreThan', {
              percent: Math.abs(change),
              month: monthLabel(-1),
            })}
          </p>
        )}
      </div>
    </section>
  )
}
