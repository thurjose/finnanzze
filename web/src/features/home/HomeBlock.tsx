import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { errorKey } from '@/api/client'
import { Skeleton } from '@/components/ui/skeleton'

interface HomeBlockProps {
  title: string
  link?: { to: string; label: string }
  /** The block shows a skeleton while it loads, and the error if it fails, on its own. */
  query: { isPending: boolean; error: unknown }
  children: ReactNode
}

/** One of the blocks of the home screen. Each one loads apart, so a slow one does not hold the others. */
export function HomeBlock({ title, link, query, children }: HomeBlockProps) {
  const { t } = useTranslation()

  return (
    <section className="bg-card rounded-xl border p-4">
      <div className="mb-4 flex items-center justify-between gap-2">
        <h2 className="text-base font-semibold">{title}</h2>
        {link && (
          <Link
            to={link.to}
            className="text-primary text-sm font-medium hover:underline"
          >
            {link.label}
          </Link>
        )}
      </div>
      {query.error ? (
        <p role="alert" className="text-destructive text-sm">
          {t(errorKey(query.error))}
        </p>
      ) : query.isPending ? (
        <Skeleton className="h-32" />
      ) : (
        children
      )}
    </section>
  )
}
