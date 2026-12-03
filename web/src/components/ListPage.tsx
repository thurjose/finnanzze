import { Plus } from 'lucide-react'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { errorKey } from '@/api/client'
import { Button } from './ui/button'
import { Skeleton } from './ui/skeleton'

interface ListPageProps {
  title: string
  newLabel: string
  onNew: () => void
  query: { isPending: boolean; error: unknown }
  children: ReactNode
}

export function ListPage({
  title,
  newLabel,
  onNew,
  query,
  children,
}: ListPageProps) {
  const { t } = useTranslation()

  return (
    <>
      <div className="mb-4 flex items-center justify-between gap-2">
        <h1 className="text-2xl">{title}</h1>
        <Button variant="outline" onClick={onNew}>
          <Plus />
          {newLabel}
        </Button>
      </div>
      {query.error ? (
        <p role="alert" className="text-destructive">
          {t(errorKey(query.error))}
        </p>
      ) : query.isPending ? (
        <div
          role="status"
          aria-label={t('common.loading')}
          className="grid gap-2"
        >
          {Array.from({ length: 4 }, (_, index) => (
            <Skeleton key={index} className="h-16" />
          ))}
        </div>
      ) : (
        children
      )}
    </>
  )
}

/** A row that opens the item for editing. */
export function ListRow({
  onClick,
  children,
}: {
  onClick: () => void
  children: ReactNode
}) {
  return (
    <li>
      <button
        type="button"
        className="focus-visible:ring-ring flex w-full items-center gap-3 rounded-md py-3 text-left outline-none focus-visible:ring-2"
        onClick={onClick}
      >
        {children}
      </button>
    </li>
  )
}
