import { useTranslation } from 'react-i18next'
import { errorKey } from '@/api/client'
import { Skeleton } from '@/components/ui/skeleton'
import { useCategories } from '@/features/categories/queries'
import { currentMonth, monthName } from '@/lib/format'
import { CardsOverview } from './CardsOverview'
import { CategorySpending } from './CategorySpending'
import { HomeBlock } from './HomeBlock'
import { MonthSummary } from './MonthSummary'
import { RecentTransactions } from './RecentTransactions'
import { ReviewCard } from './ReviewCard'
import { useSummary } from './queries'

/** Answers "how am I doing this month?" and "what will I pay?" in one screen (D-021). */
export function HomePage() {
  const { t, i18n } = useTranslation()
  const summary = useSummary()
  const categories = useCategories()

  return (
    <>
      <h1 className="mb-4 text-2xl">
        {monthName(currentMonth(), i18n.language)}
      </h1>
      <div className="grid grid-cols-1 gap-4">
        <ReviewCard />
        {summary.isError ? (
          <p role="alert" className="text-destructive">
            {t(errorKey(summary.error))}
          </p>
        ) : summary.isPending ? (
          <div role="status" aria-label={t('common.loading')}>
            <Skeleton className="h-44 rounded-2xl" />
          </div>
        ) : (
          <MonthSummary summary={summary.data} />
        )}

        {/* Two columns on larger screens, one on the phone (D-021) */}
        <div className="grid grid-cols-1 items-start gap-4 lg:grid-cols-2">
          <div className="grid grid-cols-1 gap-4">
            <HomeBlock
              title={t('home.byCategory')}
              query={{
                isPending: summary.isPending || categories.isPending,
                error: summary.error ?? categories.error,
              }}
            >
              <CategorySpending
                spending={summary.data?.categories ?? []}
                categories={categories.data ?? []}
              />
            </HomeBlock>
            <RecentTransactions toReview={summary.data?.uncategorized ?? 0} />
          </div>
          <CardsOverview />
        </div>
      </div>
    </>
  )
}
