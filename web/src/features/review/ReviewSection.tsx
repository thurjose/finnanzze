import { useId, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { errorKey } from '@/api/client'
import { formatDate, formatMoney } from '@/lib/format'
import type { ReviewTransaction } from './queries'

interface ReviewSectionProps {
  title: string
  hint: string
  count: number
  children: ReactNode
}

/** One kind of item of the review, as a card with its title, what it means and the items. */
export function ReviewSection({
  title,
  hint,
  count,
  children,
}: ReviewSectionProps) {
  const id = useId()

  return (
    <section
      aria-labelledby={id}
      className="bg-card grid gap-3 rounded-xl border p-4"
    >
      <div>
        <h2 id={id} className="mb-1 flex items-baseline gap-2 font-semibold">
          {title}
          <span className="text-muted-foreground text-sm font-medium tabular-nums">
            {count}
          </span>
        </h2>
        <p className="text-muted-foreground text-sm">{hint}</p>
      </div>
      {children}
    </section>
  )
}

/** Description, account, date and amount of a transaction, with + and − so color is not the only sign (D-029). */
export function ReviewItem({
  transaction,
}: {
  transaction: ReviewTransaction
}) {
  const isIncome = transaction.amount > 0

  return (
    <span className="flex min-w-0 flex-1 items-baseline justify-between gap-3">
      <span className="min-w-0">
        <span className="block truncate text-sm font-medium">
          {transaction.description}
        </span>
        <span className="text-muted-foreground block truncate text-xs">
          {`${transaction.accountName} · ${formatDate(transaction.date)}`}
        </span>
      </span>
      <span
        className={`text-sm font-semibold whitespace-nowrap tabular-nums ${isIncome ? 'text-income' : ''}`}
      >
        {isIncome ? '+' : '−'}
        {formatMoney(Math.abs(transaction.amount), transaction.currencyCode)}
      </span>
    </span>
  )
}

/** The error of the last answer to an item, right below it. */
export function AnswerError({ error }: { error: unknown }) {
  const { t } = useTranslation()

  return error ? (
    <p role="alert" className="text-destructive text-sm">
      {t(errorKey(error))}
    </p>
  ) : null
}
