import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import type { Schemas } from '@/api/client'
import { useAccounts } from '@/features/accounts/queries'
import { useCategories } from '@/features/categories/queries'
import { TransactionPanel } from '@/features/transactions/TransactionPanel'
import { TransactionRow } from '@/features/transactions/TransactionRow'
import { HomeBlock } from './HomeBlock'
import { useRecentTransactions } from './queries'

const count = 5

interface RecentTransactionsProps {
  /** Transactions of the month without category, which need a look (D-021). */
  toReview: number
}

export function RecentTransactions({ toReview }: RecentTransactionsProps) {
  const { t } = useTranslation()
  const transactions = useRecentTransactions(count)
  const accounts = useAccounts()
  const categories = useCategories()
  const [editing, setEditing] = useState<Schemas['TransactionResponse'] | null>(
    null,
  )
  const findAccount = (id: string) =>
    accounts.data?.find((account) => account.id === id)

  return (
    <HomeBlock
      title={t('home.recent')}
      link={{ to: '/transactions', label: t('home.seeAll') }}
      query={transactions}
    >
      {toReview > 0 && (
        <Link
          to="/transactions"
          className="bg-warning-soft text-warning mb-3 flex items-center justify-between gap-3 rounded-lg px-3 py-2 text-sm font-medium"
        >
          {t('home.toReview', { count: toReview })}
          <span className="underline">{t('home.review')}</span>
        </Link>
      )}
      {transactions.data?.items.length === 0 ? (
        <p className="text-muted-foreground text-sm">
          {t('transactions.empty')}
        </p>
      ) : (
        <ul className="divide-y">
          {transactions.data?.items.map((item) => (
            <TransactionRow
              key={item.id}
              transaction={item}
              onClick={() => setEditing(item)}
              account={findAccount(item.accountId)}
              category={categories.data?.find(
                ({ id }) => id === item.categoryId,
              )}
            />
          ))}
        </ul>
      )}
      {editing && (
        <TransactionPanel
          transaction={editing}
          account={findAccount(editing.accountId)}
          onClose={() => setEditing(null)}
        />
      )}
    </HomeBlock>
  )
}
