import { useTranslation } from 'react-i18next'
import { errorKey, type Schemas } from '@/api/client'
import {
  NativeSelect,
  NativeSelectOptGroup,
  NativeSelectOption,
} from '@/components/ui/native-select'
import { Skeleton } from '@/components/ui/skeleton'
import { useCategories } from '@/features/categories/queries'
import { useMappings, useUpdateMapping, type CategoryMapping } from './queries'

const kinds = ['expense', 'income'] as const

interface MappingNode {
  mapping: CategoryMapping
  children: MappingNode[]
}

/** Pluggy sends a flat list where each child points to its parent; a parent missing from it makes the child a root. */
function buildTree(list: CategoryMapping[]): MappingNode[] {
  const ids = new Set(list.map(({ pluggyCategoryId }) => pluggyCategoryId))
  const byParent = new Map<string | null, CategoryMapping[]>()
  for (const mapping of list) {
    const parent =
      mapping.parentId && ids.has(mapping.parentId) ? mapping.parentId : null
    byParent.set(parent, [...(byParent.get(parent) ?? []), mapping])
  }
  const nodes = (parent: string | null): MappingNode[] =>
    (byParent.get(parent) ?? []).map((mapping) => ({
      mapping,
      children: nodes(mapping.pluggyCategoryId),
    }))
  return nodes(null)
}

/** What each category of Pluggy becomes in the app (D-064). The rules come first, so this is the fallback. */
export function MappingSection() {
  const { t } = useTranslation()
  const mappings = useMappings()
  const categories = useCategories()
  const update = useUpdateMapping()

  return (
    <section
      aria-labelledby="mapping-title"
      className="bg-card mt-8 grid gap-4 rounded-xl border p-4"
    >
      <div>
        <h2 id="mapping-title" className="mb-1 font-semibold">
          {t('rules.mapping.title')}
        </h2>
        <p className="text-muted-foreground text-sm">
          {t('rules.mapping.hint')}
        </p>
      </div>

      {mappings.isError ? (
        <p role="alert" className="text-destructive text-sm">
          {t(errorKey(mappings.error))}
        </p>
      ) : mappings.isPending ? (
        <div
          role="status"
          aria-label={t('common.loading')}
          className="grid gap-2"
        >
          {Array.from({ length: 5 }, (_, index) => (
            <Skeleton key={index} className="h-10" />
          ))}
        </div>
      ) : (
        <>
          {update.isError && (
            <p role="alert" className="text-destructive text-sm">
              {t(errorKey(update.error))}
            </p>
          )}
          <ul className="divide-y">
            {buildTree(mappings.data).map((node) => (
              <MappingItem
                key={node.mapping.pluggyCategoryId}
                node={node}
                depth={0}
                categories={categories.data ?? []}
                pendingId={
                  update.isPending
                    ? update.variables.pluggyCategoryId
                    : undefined
                }
                onChange={(pluggyCategoryId, categoryId) =>
                  update.mutate({ pluggyCategoryId, categoryId })
                }
              />
            ))}
          </ul>
        </>
      )}
    </section>
  )
}

const indents = ['', 'pl-4', 'pl-8'] as const

function MappingItem({
  node,
  depth,
  categories,
  pendingId,
  onChange,
}: {
  node: MappingNode
  depth: number
  categories: Schemas['CategoryResponse'][]
  pendingId?: string
  onChange: (pluggyCategoryId: string, categoryId: string | null) => void
}) {
  const { t, i18n } = useTranslation()
  const { mapping } = node
  const name = i18n.language.startsWith('pt')
    ? mapping.namePortuguese
    : mapping.nameEnglish

  return (
    <li className={depth === 0 ? 'py-2' : undefined}>
      <div
        className={`flex flex-col gap-1.5 py-1.5 sm:flex-row sm:items-center sm:justify-between sm:gap-4 ${indents[Math.min(depth, indents.length - 1)]}`}
      >
        <span className="flex min-w-0 items-center gap-2">
          <span
            className={`truncate text-sm ${depth === 0 ? 'font-medium' : ''}`}
          >
            {name}
          </span>
          {mapping.isSuggestion && (
            <span className="bg-muted text-muted-foreground shrink-0 rounded px-1.5 py-0.5 text-xs">
              {t('rules.mapping.suggestion')}
            </span>
          )}
        </span>
        <div className="sm:w-56 sm:shrink-0">
          <NativeSelect
            size="sm"
            aria-label={t('rules.mapping.label', { name })}
            disabled={pendingId === mapping.pluggyCategoryId}
            value={mapping.categoryId ?? ''}
            onChange={(event) =>
              onChange(mapping.pluggyCategoryId, event.target.value || null)
            }
          >
            <NativeSelectOption value="">
              {t('rules.mapping.review')}
            </NativeSelectOption>
            {kinds.map((kind) => (
              <NativeSelectOptGroup
                key={kind}
                label={t(`categories.kind.${kind}`)}
              >
                {categories
                  .filter((category) => category.kind === kind)
                  .map(({ id, name: categoryName }) => (
                    <NativeSelectOption key={id} value={id}>
                      {categoryName}
                    </NativeSelectOption>
                  ))}
              </NativeSelectOptGroup>
            ))}
          </NativeSelect>
        </div>
      </div>
      {node.children.length > 0 && (
        <ul>
          {node.children.map((child) => (
            <MappingItem
              key={child.mapping.pluggyCategoryId}
              node={child}
              depth={depth + 1}
              categories={categories}
              pendingId={pendingId}
              onChange={onChange}
            />
          ))}
        </ul>
      )}
    </li>
  )
}
