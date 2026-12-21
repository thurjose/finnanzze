import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { Schemas } from '@/api/client'
import { Button } from '@/components/ui/button'
import { NativeSelect, NativeSelectOption } from '@/components/ui/native-select'
import { useCategories } from '@/features/categories/queries'
import { useUpdateTransaction } from '@/features/transactions/queries'
import type { ReviewTransaction } from './queries'
import { AnswerError, ReviewItem, ReviewSection } from './ReviewSection'

/** Imported transactions that neither a rule nor Pluggy could categorize (D-113). */
export function CategorySection({
  transactions,
}: {
  transactions: ReviewTransaction[]
}) {
  const { t } = useTranslation()
  const categories = useCategories()

  return (
    <ReviewSection
      title={t('review.uncategorized')}
      hint={t('review.uncategorizedHint')}
      count={transactions.length}
    >
      <ul className="divide-y">
        {transactions.map((transaction) => (
          <CategoryRow
            key={transaction.id}
            transaction={transaction}
            categories={categories.data ?? []}
          />
        ))}
      </ul>
      <AnswerError error={categories.error} />
    </ReviewSection>
  )
}

interface CategoryRowProps {
  transaction: ReviewTransaction
  categories: Schemas['CategoryResponse'][]
}

/** Saves only with the button, so moving through the list with the keyboard never saves by accident. */
function CategoryRow({ transaction, categories }: CategoryRowProps) {
  const { t } = useTranslation()
  const update = useUpdateTransaction(transaction.id)
  const [categoryId, setCategoryId] = useState('')
  const kind = transaction.amount > 0 ? 'income' : 'expense'
  const options = categories.filter((category) => category.kind === kind)

  return (
    <li className="grid gap-2 py-3 first:pt-0 last:pb-0 sm:grid-cols-[minmax(0,1fr)_16rem] sm:items-center sm:gap-4">
      <ReviewItem transaction={transaction} />
      <form
        className="flex gap-2"
        onSubmit={(event) => {
          event.preventDefault()
          // The update endpoint takes the whole transaction, so the rest goes as it is
          update.mutate({
            categoryId,
            amount: transaction.amount,
            date: transaction.date,
            description: transaction.description,
          })
        }}
      >
        <NativeSelect
          aria-label={t('review.categoryOf', {
            description: transaction.description,
          })}
          required
          value={categoryId}
          onChange={(event) => setCategoryId(event.target.value)}
        >
          <NativeSelectOption value="" disabled>
            {t('review.pickCategory')}
          </NativeSelectOption>
          {options.map(({ id, name }) => (
            <NativeSelectOption key={id} value={id}>
              {name}
            </NativeSelectOption>
          ))}
        </NativeSelect>
        <Button
          type="submit"
          variant="outline"
          disabled={update.isPending || categoryId === ''}
        >
          {t('common.save')}
        </Button>
      </form>
      <div className="sm:col-span-2 empty:hidden">
        <AnswerError error={update.error} />
      </div>
    </li>
  )
}
