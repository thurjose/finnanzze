import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { Schemas } from '@/api/client'
import { EditPanel } from '@/components/EditPanel'
import { ListPage, ListRow } from '@/components/ListPage'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { CategoryIcon } from './CategoryIcon'
import { useCategories, useDeleteCategory, useSaveCategory } from './queries'

type Category = Schemas['CategoryResponse']

const kinds = ['expense', 'income'] as const

// Names of Lucide icons, starting with the ones of the default categories
const icons = [
  'utensils shopping-cart house plug car heart-pulse graduation-cap gamepad-2 repeat shopping-bag',
  'receipt ellipsis briefcase arrow-down-left coins coffee bus fuel plane dumbbell',
  'paw-print baby gift shirt scissors book-open music smartphone laptop wrench',
]
  .join(' ')
  .split(' ')

const colors =
  '#D98A1C #B7791F #C0653A #D9487A #9B4DBA #4C6FD1 #2D8CD6 #4A7A8C #1AA39A #2F8F6B #6B8F3A #5A6B85'.split(
    ' ',
  )

export function CategoriesPage() {
  const { t } = useTranslation()
  const categories = useCategories()
  const [editing, setEditing] = useState<Category | 'new' | null>(null)

  return (
    <>
      <ListPage
        title={t('categories.title')}
        newLabel={t('categories.new')}
        onNew={() => setEditing('new')}
        query={categories}
      >
        {kinds.map((kind) => (
          <section key={kind} className="mb-6">
            <h2 className="mb-2 text-base">{t(`categories.kind.${kind}`)}</h2>
            <ul className="bg-card divide-y rounded-xl border px-4">
              {categories.data
                ?.filter((category) => category.kind === kind)
                .map((category) => (
                  <ListRow
                    key={category.id}
                    onClick={() => setEditing(category)}
                  >
                    <CategoryIcon category={category} />
                    <span className="truncate text-sm font-medium">
                      {category.name}
                    </span>
                  </ListRow>
                ))}
            </ul>
          </section>
        ))}
      </ListPage>
      {editing && (
        <CategoryPanel
          category={editing === 'new' ? undefined : editing}
          onClose={() => setEditing(null)}
        />
      )}
    </>
  )
}

function CategoryPanel({
  category,
  onClose,
}: {
  category?: Category
  onClose: () => void
}) {
  const { t } = useTranslation()
  const save = useSaveCategory(category?.id)
  const remove = useDeleteCategory()
  const [name, setName] = useState(category?.name ?? '')
  const [kind, setKind] = useState(category?.kind ?? 'expense')
  const [icon, setIcon] = useState(category?.icon ?? 'shopping-bag')
  const [color, setColor] = useState(category?.color ?? '#5A6B85')

  return (
    <EditPanel
      title={t(category ? 'categories.edit' : 'categories.new')}
      onClose={onClose}
      onSave={() =>
        save.mutate({ name, kind, icon, color }, { onSuccess: onClose })
      }
      onDelete={
        category && (() => remove.mutate(category.id, { onSuccess: onClose }))
      }
      deleteHint={t('categories.deleteHint')}
      isPending={save.isPending || remove.isPending}
      error={remove.error ?? save.error}
    >
      <div className="grid gap-2">
        <Label htmlFor="name">{t('common.name')}</Label>
        <div className="flex items-center gap-3">
          <CategoryIcon category={{ icon, color }} />
          <Input
            id="name"
            data-autofocus
            required
            maxLength={60}
            value={name}
            onChange={(event) => setName(event.target.value)}
          />
        </div>
      </div>
      {!category && (
        <div
          role="radiogroup"
          aria-label={t('categories.kind')}
          className="bg-muted grid grid-cols-2 gap-1 rounded-lg p-1"
        >
          {kinds.map((option) => (
            <label
              key={option}
              className="has-checked:bg-card has-focus-visible:ring-ring rounded-md py-2 text-center text-sm font-medium has-checked:shadow-sm has-focus-visible:ring-2"
            >
              <input
                type="radio"
                name="kind"
                className="sr-only"
                checked={kind === option}
                onChange={() => setKind(option)}
              />
              {t(`categories.kind.${option}`)}
            </label>
          ))}
        </div>
      )}
      <div
        role="radiogroup"
        aria-label={t('categories.color')}
        className="grid grid-cols-6 gap-2"
      >
        {/* A color outside the list, from another version, still appears as the current one */}
        {[...new Set([...colors, category?.color ?? colors[0]!])].map(
          (option) => (
            <label
              key={option}
              className="has-checked:border-foreground has-focus-visible:ring-ring mx-auto rounded-full border-2 border-transparent p-0.5 has-focus-visible:ring-2"
            >
              <input
                type="radio"
                name="color"
                className="sr-only"
                aria-label={option}
                checked={color === option}
                onChange={() => setColor(option)}
              />
              <span
                className="block size-7 rounded-full"
                style={{ backgroundColor: option }}
              />
            </label>
          ),
        )}
      </div>
      <div
        role="radiogroup"
        aria-label={t('categories.icon')}
        className="grid grid-cols-6 gap-2"
      >
        {icons.map((option) => (
          <label
            key={option}
            className="has-checked:border-primary has-focus-visible:ring-ring mx-auto rounded-xl border-2 border-transparent p-0.5 has-focus-visible:ring-2"
          >
            <input
              type="radio"
              name="icon"
              className="sr-only"
              aria-label={option}
              checked={icon === option}
              onChange={() => setIcon(option)}
            />
            <CategoryIcon category={{ icon: option, color }} />
          </label>
        ))}
      </div>
    </EditPanel>
  )
}
