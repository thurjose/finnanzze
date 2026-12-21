import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { useDeleteTransaction } from '@/features/transactions/queries'
import { useKeepWithoutMatch, type ReviewTransaction } from './queries'
import { AnswerError, ReviewItem, ReviewSection } from './ReviewSection'

/** Manual transactions of synced accounts that found no pair at Pluggy after 5 days (D-068). */
export function UnmatchedSection({
  transactions,
}: {
  transactions: ReviewTransaction[]
}) {
  const { t } = useTranslation()

  return (
    <ReviewSection
      title={t('review.unmatched')}
      hint={t('review.unmatchedHint')}
      count={transactions.length}
    >
      <ul className="divide-y">
        {transactions.map((transaction) => (
          <UnmatchedRow key={transaction.id} transaction={transaction} />
        ))}
      </ul>
    </ReviewSection>
  )
}

function UnmatchedRow({ transaction }: { transaction: ReviewTransaction }) {
  const { t } = useTranslation()
  const keep = useKeepWithoutMatch()
  const remove = useDeleteTransaction(transaction.id)
  // Deleting asks once more, as in the edit panels
  const [isConfirming, setIsConfirming] = useState(false)
  const isPending = keep.isPending || remove.isPending

  return (
    <li className="grid gap-2 py-3 first:pt-0 last:pb-0">
      <ReviewItem transaction={transaction} />
      <div className="flex flex-wrap gap-2">
        <Button
          size="sm"
          variant="outline"
          disabled={isPending}
          onClick={() => {
            remove.reset()
            keep.mutate(transaction.id)
          }}
        >
          {t('review.keepOne')}
        </Button>
        <Button
          size="sm"
          variant="ghost"
          className="text-destructive hover:text-destructive"
          disabled={isPending}
          onClick={() => {
            if (isConfirming) {
              keep.reset()
              remove.mutate()
            } else {
              setIsConfirming(true)
            }
          }}
        >
          {t(isConfirming ? 'common.confirmDelete' : 'common.delete')}
        </Button>
      </div>
      <AnswerError error={keep.error ?? remove.error} />
    </li>
  )
}
