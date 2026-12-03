import { ArrowLeftRight, CircleHelp } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import type { Schemas } from '@/api/client'
import { ListRow } from '@/components/ListPage'
import { formatDate, formatMoney } from '@/lib/format'
import { CategoryIcon } from '@/features/categories/CategoryIcon'

interface TransactionRowProps {
  transaction: Schemas['TransactionResponse']
  onClick: () => void
  account?: Schemas['AccountResponse']
  category?: Schemas['CategoryResponse']
}

export function TransactionRow({
  transaction,
  onClick,
  account,
  category,
}: TransactionRowProps) {
  const { t } = useTranslation()
  const isTransfer = transaction.transferId !== null
  const isIncome = transaction.amount > 0 && !isTransfer
  const amount = formatMoney(
    Math.abs(transaction.amount),
    account?.currencyCode,
  )

  return (
    <ListRow onClick={onClick}>
      <CategoryIcon category={isTransfer ? undefined : category}>
        {isTransfer ? <ArrowLeftRight /> : <CircleHelp />}
      </CategoryIcon>
      <span className="min-w-0 flex-1">
        <span className="block truncate text-sm font-medium">
          {transaction.description}
          {transaction.installmentNumber &&
            ` (${transaction.installmentNumber}/${transaction.installmentCount})`}
        </span>
        <span className="text-muted-foreground block truncate text-xs">
          {isTransfer ? (
            t('transactions.transfer')
          ) : category ? (
            category.name
          ) : (
            <span className="text-warning font-medium">
              {t('transactions.noCategory')}
            </span>
          )}
          {` · ${formatDate(transaction.date)} · ${account?.name}`}
        </span>
      </span>
      <span
        className={`text-sm font-semibold whitespace-nowrap tabular-nums ${isIncome ? 'text-income' : isTransfer ? 'text-muted-foreground' : ''}`}
      >
        {transaction.amount > 0 ? '+' : '−'}
        {amount}
      </span>
    </ListRow>
  )
}
