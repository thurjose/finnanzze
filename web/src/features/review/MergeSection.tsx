import { useId, useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { Schemas } from '@/api/client'
import { Button } from '@/components/ui/button'
import {
  useKeepWithoutMatch,
  useMerge,
  type ReviewTransaction,
} from './queries'
import { AnswerError, ReviewItem, ReviewSection } from './ReviewSection'

type Match = Schemas['AmbiguousMatch']

/** Groups where a manual transaction could be merged with more than one imported one (D-068). */
export function MergeSection({ matches }: { matches: Match[] }) {
  const { t } = useTranslation()

  return (
    <ReviewSection
      title={t('review.ambiguous')}
      hint={t('review.ambiguousHint')}
      count={matches.length}
    >
      <ul className="grid gap-3">
        {matches.map((match) => (
          <MergeGroup key={match.manual[0]?.id} match={match} />
        ))}
      </ul>
    </ReviewSection>
  )
}

/** The user picks one manual and one imported transaction, one pair at a time, or keeps a manual one alone. */
function MergeGroup({ match }: { match: Match }) {
  const { t } = useTranslation()
  const merge = useMerge()
  const keep = useKeepWithoutMatch()
  const [manualId, setManualId] = useState<string | null>(null)
  const [importedId, setImportedId] = useState<string | null>(null)
  // After a merge the group is read again, and a chosen transaction may no longer be in it
  const manual = match.manual.find(({ id }) => id === manualId)
  const imported = match.imported.find(({ id }) => id === importedId)
  const isPending = merge.isPending || keep.isPending

  return (
    <li className="grid gap-3 rounded-lg border p-3">
      <div className="grid gap-3 sm:grid-cols-2 sm:gap-4">
        <Choices
          legend={t('review.manual')}
          transactions={match.manual}
          selected={manual?.id}
          onSelect={setManualId}
        />
        <Choices
          legend={t('review.imported')}
          transactions={match.imported}
          selected={imported?.id}
          onSelect={setImportedId}
        />
      </div>
      <p className="text-muted-foreground text-xs">{t('review.mergeHint')}</p>
      <div className="flex flex-wrap gap-2">
        <Button
          size="sm"
          disabled={isPending || !manual || !imported}
          onClick={() => {
            keep.reset()
            if (manual && imported) {
              merge.mutate({ manualId: manual.id, importedId: imported.id })
            }
          }}
        >
          {t('review.merge')}
        </Button>
        <Button
          size="sm"
          variant="outline"
          disabled={isPending || !manual}
          onClick={() => {
            merge.reset()
            if (manual) {
              keep.mutate(manual.id)
            }
          }}
        >
          {t('review.keep')}
        </Button>
      </div>
      <AnswerError error={merge.error ?? keep.error} />
    </li>
  )
}

interface ChoicesProps {
  legend: string
  transactions: ReviewTransaction[]
  selected?: string
  onSelect: (id: string) => void
}

function Choices({ legend, transactions, selected, onSelect }: ChoicesProps) {
  // Each group needs its own name, or choosing in one group would clear the others
  const name = useId()

  return (
    <fieldset className="grid content-start gap-2">
      <legend className="text-muted-foreground mb-2 text-xs font-medium">
        {legend}
      </legend>
      {transactions.map((transaction) => (
        <label
          key={transaction.id}
          className="has-checked:border-primary has-checked:bg-accent has-focus-visible:ring-ring flex items-center gap-3 rounded-lg border px-3 py-2 has-focus-visible:ring-2"
        >
          <input
            type="radio"
            name={name}
            className="accent-primary size-4 shrink-0"
            checked={selected === transaction.id}
            onChange={() => onSelect(transaction.id)}
          />
          <ReviewItem transaction={transaction} />
        </label>
      ))}
    </fieldset>
  )
}
