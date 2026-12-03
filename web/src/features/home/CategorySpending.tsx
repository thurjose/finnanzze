import { CircleHelp } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import type { Schemas } from '@/api/client'
import { CategoryIcon } from '@/features/categories/CategoryIcon'
import { formatMoney } from '@/lib/format'

interface CategorySpendingProps {
  spending: Schemas['CategorySpendingResponse'][]
  categories: Schemas['CategoryResponse'][]
}

/** Icon and bar for each category (D-023). The bars compare with the highest one, and the percent with the total. */
export function CategorySpending({
  spending,
  categories,
}: CategorySpendingProps) {
  const { t } = useTranslation()
  const total = spending.reduce((sum, { amount }) => sum + amount, 0)
  const highest = Math.max(0, ...spending.map(({ amount }) => amount))

  if (spending.length === 0) {
    return (
      <p className="text-muted-foreground text-sm">{t('home.noSpending')}</p>
    )
  }

  return (
    <ul className="grid gap-3">
      {spending.map(({ categoryId, amount }) => {
        const category = categories.find(({ id }) => id === categoryId)
        return (
          <li key={categoryId ?? 'none'} className="flex items-center gap-3">
            <CategoryIcon category={category}>
              <CircleHelp />
            </CategoryIcon>
            <div className="grid min-w-0 flex-1 gap-1.5">
              <div className="flex justify-between gap-3 text-sm">
                <span className="truncate font-medium">
                  {category?.name ?? t('transactions.noCategory')}
                  <span className="text-muted-foreground ml-2 text-xs">
                    {Math.round((amount / total) * 100)}%
                  </span>
                </span>
                <span className="tabular-nums">{formatMoney(amount)}</span>
              </div>
              <div className="bg-muted h-1.5 overflow-hidden rounded-full">
                <div
                  className="bg-muted-foreground h-full rounded-full"
                  style={{
                    width: `${(amount / highest) * 100}%`,
                    backgroundColor: category?.color,
                  }}
                />
              </div>
            </div>
          </li>
        )
      })}
    </ul>
  )
}
