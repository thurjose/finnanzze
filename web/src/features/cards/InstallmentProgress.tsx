import { useTranslation } from 'react-i18next'
import type { Schemas } from '@/api/client'
import { formatMoney } from '@/lib/format'

/** Above this the blocks would be too thin to tell apart, so they become one bar (D-023). */
const maxBlocks = 24

interface InstallmentProgressProps {
  purchase: Schemas['InstallmentPurchaseResponse']
  currency?: string
}

export function InstallmentProgress({
  purchase,
  currency,
}: InstallmentProgressProps) {
  const { t } = useTranslation()
  const { count, chargedCount, total, remaining } = purchase
  const left = count - chargedCount
  // The first installment can have a few cents more, so the common amount comes from what is left
  const amount = remaining / left

  return (
    <div className="grid gap-1.5">
      <div className="flex justify-between gap-3 text-sm">
        <span className="truncate font-medium">{purchase.description}</span>
        <span className="whitespace-nowrap tabular-nums">
          {t('cards.installmentsOf', {
            count,
            amount: formatMoney(amount, currency),
          })}
        </span>
      </div>
      <div
        role="img"
        aria-label={t('cards.charged', { charged: chargedCount, count })}
        className="flex gap-0.5"
      >
        {count <= maxBlocks ? (
          Array.from({ length: count }, (_, index) => (
            <span
              key={index}
              className={`h-2 flex-1 rounded-sm ${index < chargedCount ? 'bg-primary' : 'bg-muted'}`}
            />
          ))
        ) : (
          <span className="bg-muted h-2 w-full overflow-hidden rounded-full">
            <span
              className="bg-primary block h-full"
              style={{ width: `${(chargedCount / count) * 100}%` }}
            />
          </span>
        )}
      </div>
      <p className="text-muted-foreground text-xs">
        {t('cards.installmentsSummary', {
          total: formatMoney(total, currency),
          charged: chargedCount,
          count,
          left,
          remaining: formatMoney(remaining, currency),
        })}
      </p>
    </div>
  )
}
