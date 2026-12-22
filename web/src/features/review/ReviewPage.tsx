import { CircleCheck } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { errorKey } from '@/api/client'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { CategorySection } from './CategorySection'
import { MergeSection } from './MergeSection'
import { useReview } from './queries'
import { TransferSection } from './TransferSection'
import { UnmatchedSection } from './UnmatchedSection'

/** What the sync could not settle alone (D-113): each kind in its own section, hidden when empty (D-114). */
export function ReviewPage() {
  const { t } = useTranslation()
  const review = useReview()

  return (
    <>
      <h1 className="mb-1 text-2xl">{t('review.title')}</h1>
      <p className="text-muted-foreground mb-4 text-sm">{t('review.hint')}</p>

      {review.isError ? (
        <p role="alert" className="text-destructive">
          {t(errorKey(review.error))}
        </p>
      ) : review.isPending ? (
        <div
          role="status"
          aria-label={t('common.loading')}
          className="grid gap-4"
        >
          <Skeleton className="h-48 rounded-xl" />
          <Skeleton className="h-32 rounded-xl" />
        </div>
      ) : review.data.count === 0 ? (
        <div className="grid justify-items-center gap-3 py-12 text-center">
          <CircleCheck aria-hidden className="text-primary size-10" />
          <p className="font-medium">{t('review.empty')}</p>
          <p className="text-muted-foreground max-w-sm text-sm">
            {t('review.emptyHint')}
          </p>
          <Button asChild variant="outline">
            <Link to="/transactions">{t('review.seeTransactions')}</Link>
          </Button>
        </div>
      ) : (
        <div className="grid gap-4">
          {review.data.transfers.length > 0 && (
            <TransferSection transfers={review.data.transfers} />
          )}
          {review.data.ambiguous.length > 0 && (
            <MergeSection matches={review.data.ambiguous} />
          )}
          {review.data.uncategorized.length > 0 && (
            <CategorySection transactions={review.data.uncategorized} />
          )}
          {review.data.unmatched.length > 0 && (
            <UnmatchedSection transactions={review.data.unmatched} />
          )}
        </div>
      )}
    </>
  )
}
