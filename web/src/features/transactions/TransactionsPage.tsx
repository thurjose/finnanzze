import { useInfiniteQuery } from '@tanstack/react-query'
import {
  ArrowLeftRight,
  ChevronLeft,
  ChevronRight,
  CircleHelp,
} from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { api, errorKey, read, type Schemas } from '@/api/client'
import { ListRow } from '@/components/ListPage'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import {
  addMonths,
  currentMonth,
  formatDate,
  formatMoney,
  monthName,
  monthRange,
} from '@/lib/format'
import { useAccounts } from '@/features/accounts/queries'
import { CategoryIcon } from '@/features/categories/CategoryIcon'
import { useCategories } from '@/features/categories/queries'
import { TransactionPanel } from './TransactionPanel'

export function TransactionsPage() {
  const { t, i18n } = useTranslation()
  const [month, setMonth] = useState(currentMonth)
  const [editing, setEditing] = useState<Schemas['TransactionResponse'] | null>(
    null,
  )
  const { from, to } = monthRange(month)

  const accounts = useAccounts()
  const categories = useCategories()
  const transactions = useInfiniteQuery({
    queryKey: ['transactions', from],
    queryFn: ({ pageParam }) =>
      read(
        api.GET('/api/transactions', {
          params: { query: { From: from, To: to, Page: pageParam } },
        }),
      ),
    initialPageParam: 1,
    getNextPageParam: ({ page, pageSize, totalItems }) =>
      page * pageSize < totalItems ? page + 1 : undefined,
  })

  const items = transactions.data?.pages.flatMap((page) => page.items) ?? []
  const error = transactions.error ?? accounts.error ?? categories.error
  const isLoading =
    transactions.isPending || accounts.isPending || categories.isPending

  return (
    <>
      <div className="mb-4 flex items-center justify-between gap-2">
        <h1 className="text-2xl">{t('transactions.title')}</h1>
        <div className="flex items-center">
          <Button
            variant="ghost"
            size="icon"
            aria-label={t('transactions.previousMonth')}
            onClick={() => setMonth(addMonths(month, -1))}
          >
            <ChevronLeft />
          </Button>
          <span
            aria-live="polite"
            className="min-w-32 text-center text-sm font-medium"
          >
            {monthName(month, i18n.language)}
          </span>
          <Button
            variant="ghost"
            size="icon"
            aria-label={t('transactions.nextMonth')}
            onClick={() => setMonth(addMonths(month, 1))}
          >
            <ChevronRight />
          </Button>
        </div>
      </div>

      {error ? (
        <p role="alert" className="text-destructive">
          {t(errorKey(error))}
        </p>
      ) : isLoading ? (
        <div
          role="status"
          aria-label={t('common.loading')}
          className="grid gap-2"
        >
          {Array.from({ length: 6 }, (_, index) => (
            <Skeleton key={index} className="h-16" />
          ))}
        </div>
      ) : items.length === 0 ? (
        <p className="text-muted-foreground py-12 text-center">
          {t('transactions.empty')}
        </p>
      ) : (
        <ul className="bg-card divide-y rounded-xl border px-4">
          {items.map((item) => (
            <TransactionRow
              key={item.id}
              transaction={item}
              onClick={() => setEditing(item)}
              account={accounts.data?.find(({ id }) => id === item.accountId)}
              category={categories.data?.find(
                ({ id }) => id === item.categoryId,
              )}
            />
          ))}
        </ul>
      )}

      {transactions.hasNextPage && (
        <Button
          variant="outline"
          className="mt-4 w-full"
          disabled={transactions.isFetchingNextPage}
          onClick={() => void transactions.fetchNextPage()}
        >
          {t('transactions.loadMore')}
        </Button>
      )}

      {editing && (
        <TransactionPanel
          transaction={editing}
          account={accounts.data?.find(({ id }) => id === editing.accountId)}
          onClose={() => setEditing(null)}
        />
      )}
    </>
  )
}

interface TransactionRowProps {
  transaction: Schemas['TransactionResponse']
  onClick: () => void
  account?: Schemas['AccountResponse']
  category?: Schemas['CategoryResponse']
}

function TransactionRow({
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
