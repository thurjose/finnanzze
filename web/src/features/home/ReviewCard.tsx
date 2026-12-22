import { ChevronRight, ClipboardCheck } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { useReview } from '@/features/review/queries'

/** Leads to the review when the sync left something for the user (D-114). Shows nothing otherwise. */
export function ReviewCard() {
  const { t } = useTranslation()
  const review = useReview()
  const count = review.data?.count ?? 0

  // While it loads or if it fails, the card stays out: the review page shows its own error
  if (count === 0) {
    return null
  }

  return (
    <Link
      to="/review"
      className="bg-warning-soft text-warning focus-visible:ring-ring flex items-center gap-3 rounded-xl px-4 py-3 font-medium outline-none focus-visible:ring-2"
    >
      <ClipboardCheck aria-hidden className="size-5 shrink-0" />
      <span className="flex-1">{t('review.card', { count })}</span>
      <span className="flex items-center gap-1 text-sm underline">
        {t('review.open')}
        <ChevronRight aria-hidden className="size-4" />
      </span>
    </Link>
  )
}
