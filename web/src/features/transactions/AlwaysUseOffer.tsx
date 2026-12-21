import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { errorKey, type Schemas } from '@/api/client'
import { Panel } from '@/components/Panel'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { CategoryIcon } from '@/features/categories/CategoryIcon'
import { ruleTextMaxLength, useSaveRule } from '@/features/rules/queries'

interface AlwaysUseOfferProps {
  category: Schemas['CategoryResponse']
  description: string
  onClose: () => void
}

/**
 * Shown after the user changes the category of a transaction (D-065): a rule from the correction, with the piece of
 * the description editable. Declining closes without creating anything.
 */
export function AlwaysUseOffer({
  category,
  description,
  onClose,
}: AlwaysUseOfferProps) {
  const { t } = useTranslation()
  const save = useSaveRule()
  const [text, setText] = useState(
    description.trim().slice(0, ruleTextMaxLength),
  )

  if (save.isSuccess) {
    const { categorized } = save.data
    return (
      <Panel title={t('rules.offer.created')} onClose={onClose}>
        <div className="grid gap-5">
          <p role="status">
            {categorized > 0
              ? t('rules.categorized', { count: categorized })
              : t('rules.offer.createdHint')}
          </p>
          <Button size="lg" data-autofocus onClick={onClose}>
            {t('common.close')}
          </Button>
        </div>
      </Panel>
    )
  }

  return (
    <Panel
      title={t('rules.offer.title', { category: category.name })}
      onClose={onClose}
    >
      <form
        className="grid gap-5"
        onSubmit={(event) => {
          event.preventDefault()
          save.mutate({ categoryId: category.id, descriptionContains: text })
        }}
      >
        <div className="flex items-center gap-3">
          <CategoryIcon category={category} />
          <p className="text-muted-foreground text-sm">
            {t('rules.offer.hint')}
          </p>
        </div>
        <div className="grid gap-2">
          <Label htmlFor="offer-text">{t('rules.offer.text')}</Label>
          <Input
            id="offer-text"
            data-autofocus
            required
            maxLength={ruleTextMaxLength}
            value={text}
            onChange={(event) => setText(event.target.value)}
          />
        </div>
        {save.isError && (
          <p role="alert" className="text-destructive text-sm">
            {t(errorKey(save.error))}
          </p>
        )}
        <div className="grid gap-2">
          <Button type="submit" size="lg" disabled={save.isPending}>
            {t('rules.offer.accept')}
          </Button>
          <Button type="button" variant="ghost" onClick={onClose}>
            {t('rules.offer.decline')}
          </Button>
        </div>
      </form>
    </Panel>
  )
}
