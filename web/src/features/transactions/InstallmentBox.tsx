import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { errorKey, type Schemas } from '@/api/client'
import { Button } from '@/components/ui/button'
import { useDeleteInstallments } from '@/features/cards/queries'
import { formatMoney } from '@/lib/format'

interface InstallmentBoxProps {
  transaction: Schemas['TransactionResponse']
  account?: Schemas['AccountResponse']
  onDeleted: () => void
}

/** Shows which installment this is, and asks what to delete: the whole purchase or only what is left. */
export function InstallmentBox({
  transaction,
  account,
  onDeleted,
}: InstallmentBoxProps) {
  const { t } = useTranslation()
  const remove = useDeleteInstallments(transaction.installmentPurchaseId ?? '')
  const [isAsking, setIsAsking] = useState(false)

  return (
    <div className="bg-muted grid justify-items-center gap-2 rounded-xl p-4 text-center">
      <p className="font-display text-2xl font-bold tabular-nums">
        {formatMoney(Math.abs(transaction.amount), account?.currencyCode)}
      </p>
      <p className="text-muted-foreground text-sm">
        {t('transactions.installment', {
          number: transaction.installmentNumber,
          count: transaction.installmentCount,
        })}
      </p>
      {isAsking ? (
        <div className="flex flex-wrap justify-center gap-2">
          {(['future', 'all'] as const).map((scope) => (
            <Button
              key={scope}
              type="button"
              variant="outline"
              size="sm"
              className="text-destructive hover:text-destructive"
              disabled={remove.isPending}
              onClick={() => remove.mutate(scope, { onSuccess: onDeleted })}
            >
              {t(`transactions.deleteScope.${scope}`)}
            </Button>
          ))}
        </div>
      ) : (
        <Button
          type="button"
          variant="outline"
          size="sm"
          onClick={() => setIsAsking(true)}
        >
          {t('transactions.deletePurchase')}
        </Button>
      )}
      {remove.isError && (
        <p role="alert" className="text-destructive text-sm">
          {t(errorKey(remove.error))}
        </p>
      )}
    </div>
  )
}
