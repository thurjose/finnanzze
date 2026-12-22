import { ArrowDown, ArrowRight, UserCheck } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import type { Schemas } from '@/api/client'
import { Button } from '@/components/ui/button'
import { useConfirmTransfer, useDismissTransfer } from './queries'
import { AnswerError, ReviewItem, ReviewSection } from './ReviewSection'

type Suggestion = Schemas['TransferSuggestion']

/** Pairs that look like a transfer between own accounts, which only the user confirms (D-011, D-066). */
export function TransferSection({ transfers }: { transfers: Suggestion[] }) {
  const { t } = useTranslation()

  return (
    <ReviewSection
      title={t('review.transfers')}
      hint={t('review.transfersHint')}
      count={transfers.length}
    >
      <ul className="grid gap-3">
        {transfers.map((suggestion) => (
          <TransferRow
            key={`${suggestion.outgoing.id}-${suggestion.incoming.id}`}
            suggestion={suggestion}
          />
        ))}
      </ul>
    </ReviewSection>
  )
}

function TransferRow({ suggestion }: { suggestion: Suggestion }) {
  const { t } = useTranslation()
  const confirm = useConfirmTransfer()
  const dismiss = useDismissTransfer()
  const { outgoing, incoming, samePerson } = suggestion
  const pair = { outgoingId: outgoing.id, incomingId: incoming.id }
  const isPending = confirm.isPending || dismiss.isPending

  return (
    <li className="grid gap-3 rounded-lg border p-3">
      {/* One side above the other on the phone, side by side on larger screens */}
      <div className="grid items-center gap-2 sm:grid-cols-[minmax(0,1fr)_auto_minmax(0,1fr)] sm:gap-4">
        <div className="grid gap-1">
          <span className="text-muted-foreground text-xs font-medium">
            {t('review.outgoing')}
          </span>
          <ReviewItem transaction={outgoing} />
        </div>
        <ArrowDown
          aria-hidden
          className="text-muted-foreground size-4 justify-self-center sm:hidden"
        />
        <ArrowRight
          aria-hidden
          className="text-muted-foreground hidden size-4 sm:block"
        />
        <div className="grid gap-1">
          <span className="text-muted-foreground text-xs font-medium">
            {t('review.incoming')}
          </span>
          <ReviewItem transaction={incoming} />
        </div>
      </div>

      {samePerson && (
        <p className="text-primary flex items-center gap-1.5 text-xs font-medium">
          <UserCheck className="size-4 shrink-0" />
          {t('review.samePerson')}
        </p>
      )}

      <div className="flex flex-wrap gap-2">
        <Button
          size="sm"
          disabled={isPending}
          onClick={() => {
            dismiss.reset()
            confirm.mutate(pair)
          }}
        >
          {t('review.confirmTransfer')}
        </Button>
        <Button
          size="sm"
          variant="outline"
          disabled={isPending}
          onClick={() => {
            confirm.reset()
            dismiss.mutate(pair)
          }}
        >
          {t('review.dismissTransfer')}
        </Button>
      </div>
      <AnswerError error={confirm.error ?? dismiss.error} />
    </li>
  )
}
