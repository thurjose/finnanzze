import { ChevronDown, ChevronUp } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { errorKey, type Schemas } from '@/api/client'
import { ListPage } from '@/components/ListPage'
import { Button } from '@/components/ui/button'
import { useAccounts } from '@/features/accounts/queries'
import { CategoryIcon } from '@/features/categories/CategoryIcon'
import { useCategories } from '@/features/categories/queries'
import { formatMoney } from '@/lib/format'
import { MappingSection } from './MappingSection'
import { RulePanel } from './RulePanel'
import { useReorderRules, useRules, type CategoryRule } from './queries'

/**
 * The categorization rules in their order, and below them what each Pluggy category becomes (D-064, D-065, D-114).
 * Opened from the settings, as the menu has no room for it.
 */
export function RulesPage() {
  const { t } = useTranslation()
  const rules = useRules()
  const categories = useCategories()
  const accounts = useAccounts()
  const reorder = useReorderRules()
  const [editing, setEditing] = useState<CategoryRule | 'new' | null>(null)
  // How many transactions the last saved rule categorized, shown until the next one is saved
  const [categorized, setCategorized] = useState(0)

  const list = rules.data ?? []

  function move(index: number, offset: -1 | 1) {
    const ids = list.map(({ id }) => id)
    const [moved] = ids.splice(index, 1)
    ids.splice(index + offset, 0, moved!)
    reorder.mutate(ids)
  }

  return (
    <>
      <ListPage
        title={t('rules.title')}
        newLabel={t('rules.new')}
        onNew={() => setEditing('new')}
        query={rules}
      >
        <p className="text-muted-foreground mb-4 text-sm">{t('rules.hint')}</p>
        {categorized > 0 && (
          <p
            role="status"
            className="bg-accent text-accent-foreground mb-4 rounded-lg px-4 py-3 text-sm"
          >
            {t('rules.categorized', { count: categorized })}
          </p>
        )}
        {reorder.isError && (
          <p role="alert" className="text-destructive mb-4 text-sm">
            {t(errorKey(reorder.error))}
          </p>
        )}
        {list.length === 0 ? (
          <p className="text-muted-foreground py-12 text-center">
            {t('rules.empty')}
          </p>
        ) : (
          <ol
            aria-label={t('rules.title')}
            className="bg-card divide-y rounded-xl border px-4"
          >
            {list.map((rule, index) => {
              const category = categories.data?.find(
                ({ id }) => id === rule.categoryId,
              )
              return (
                <li key={rule.id} className="flex items-center gap-2">
                  <button
                    type="button"
                    className="focus-visible:ring-ring flex min-w-0 flex-1 items-center gap-3 rounded-md py-3 text-left outline-none focus-visible:ring-2"
                    onClick={() => setEditing(rule)}
                  >
                    <span className="text-muted-foreground w-5 shrink-0 text-right text-xs tabular-nums">
                      {index + 1}
                    </span>
                    <CategoryIcon category={category} />
                    <span className="min-w-0 flex-1">
                      <span className="block truncate text-sm font-medium">
                        {category?.name ?? '…'}
                      </span>
                      <span className="text-muted-foreground block text-xs break-words">
                        <RuleSummary rule={rule} accounts={accounts.data} />
                      </span>
                    </span>
                  </button>
                  <div className="flex shrink-0 flex-col sm:flex-row">
                    <Button
                      variant="ghost"
                      size="icon-sm"
                      aria-label={t('rules.moveUp', { position: index + 1 })}
                      disabled={index === 0 || reorder.isPending}
                      onClick={() => move(index, -1)}
                    >
                      <ChevronUp />
                    </Button>
                    <Button
                      variant="ghost"
                      size="icon-sm"
                      aria-label={t('rules.moveDown', { position: index + 1 })}
                      disabled={index === list.length - 1 || reorder.isPending}
                      onClick={() => move(index, 1)}
                    >
                      <ChevronDown />
                    </Button>
                  </div>
                </li>
              )
            })}
          </ol>
        )}
      </ListPage>

      <MappingSection />

      {editing && (
        <RulePanel
          rule={editing === 'new' ? undefined : editing}
          onClose={() => setEditing(null)}
          onSaved={setCategorized}
        />
      )}
    </>
  )
}

/** The conditions of a rule in one line, such as: contains "ifood" · expenses · up to R$ 50,00. */
function RuleSummary({
  rule,
  accounts,
}: {
  rule: CategoryRule
  accounts?: Schemas['AccountResponse'][]
}) {
  const { t } = useTranslation()
  const parts: string[] = []

  if (rule.descriptionContains) {
    parts.push(t('rules.summary.contains', { text: rule.descriptionContains }))
  }
  if (rule.descriptionStartsWith) {
    parts.push(
      t('rules.summary.startsWith', { text: rule.descriptionStartsWith }),
    )
  }
  if (rule.counterpartDocument) {
    parts.push(
      t('rules.summary.document', { document: rule.counterpartDocument }),
    )
  }
  if (rule.accountId) {
    parts.push(
      accounts?.find(({ id }) => id === rule.accountId)?.name ??
        t('rules.summary.someAccount'),
    )
  }
  if (rule.direction) {
    parts.push(t(`rules.summary.${rule.direction}`))
  }
  if (rule.minAmount !== null && rule.maxAmount !== null) {
    parts.push(
      t('rules.summary.between', {
        min: formatMoney(rule.minAmount),
        max: formatMoney(rule.maxAmount),
      }),
    )
  } else if (rule.minAmount !== null) {
    parts.push(t('rules.summary.from', { min: formatMoney(rule.minAmount) }))
  } else if (rule.maxAmount !== null) {
    parts.push(t('rules.summary.upTo', { max: formatMoney(rule.maxAmount) }))
  }

  return parts.join(' · ')
}
