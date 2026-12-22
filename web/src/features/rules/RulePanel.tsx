import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { EditPanel } from '@/components/EditPanel'
import { MoneyInput } from '@/components/MoneyInput'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import {
  NativeSelect,
  NativeSelectOptGroup,
  NativeSelectOption,
} from '@/components/ui/native-select'
import { useAccounts } from '@/features/accounts/queries'
import { useCategories } from '@/features/categories/queries'
import {
  ruleTextMaxLength,
  useDeleteRule,
  useSaveRule,
  type CategoryRule,
} from './queries'

const kinds = ['expense', 'income'] as const
/** Empty is both directions, as null in the API. */
const directions = ['', 'income', 'expense'] as const

const moneyInputClass =
  'border-input focus-visible:ring-ring h-9 w-full rounded-md border bg-transparent px-3 tabular-nums outline-none focus-visible:ring-2'

/** Whole cents from an amount of the API; no amount becomes 0, the same as "no limit" on the screen. */
function toCents(amount: number | null | undefined): number {
  return Math.round((amount ?? 0) * 100)
}

/** A limit of zero means none: a rule for transactions of exactly R$ 0,00 would never be useful. */
function toAmount(cents: number): number | null {
  return cents === 0 ? null : cents / 100
}

/** Empty fields are sent as null, so the API ignores them. */
function optional(text: string): string | null {
  return text.trim() === '' ? null : text.trim()
}

interface RulePanelProps {
  rule?: CategoryRule
  onClose: () => void
  /** Receives how many transactions without a category the saved rule categorized. */
  onSaved: (categorized: number) => void
}

export function RulePanel({ rule, onClose, onSaved }: RulePanelProps) {
  const { t } = useTranslation()
  const categories = useCategories()
  const accounts = useAccounts()
  const save = useSaveRule(rule?.id)
  const remove = useDeleteRule()

  const [categoryId, setCategoryId] = useState(rule?.categoryId ?? '')
  const [contains, setContains] = useState(rule?.descriptionContains ?? '')
  const [startsWith, setStartsWith] = useState(
    rule?.descriptionStartsWith ?? '',
  )
  const [counterpart, setCounterpart] = useState(
    rule?.counterpartDocument ?? '',
  )
  const [accountId, setAccountId] = useState(rule?.accountId ?? '')
  const [direction, setDirection] = useState<(typeof directions)[number]>(
    rule?.direction ?? '',
  )
  const [minCents, setMinCents] = useState(toCents(rule?.minAmount))
  const [maxCents, setMaxCents] = useState(toCents(rule?.maxAmount))

  return (
    <EditPanel
      title={t(rule ? 'rules.edit' : 'rules.new')}
      onClose={onClose}
      onSave={() =>
        save.mutate(
          {
            categoryId,
            descriptionContains: optional(contains),
            descriptionStartsWith: optional(startsWith),
            counterpartDocument: optional(counterpart),
            accountId: accountId || null,
            direction: direction || null,
            minAmount: toAmount(minCents),
            maxAmount: toAmount(maxCents),
          },
          {
            onSuccess: ({ categorized }) => {
              onSaved(categorized)
              onClose()
            },
          },
        )
      }
      onDelete={
        rule &&
        (() =>
          remove.mutate(rule.id, {
            onSuccess: () => {
              onSaved(0)
              onClose()
            },
          }))
      }
      deleteHint={t('rules.deleteHint')}
      isPending={save.isPending || remove.isPending}
      error={remove.error ?? save.error}
    >
      <div className="grid gap-2">
        <Label htmlFor="rule-category">{t('rules.category')}</Label>
        <NativeSelect
          id="rule-category"
          data-autofocus
          required
          value={categoryId}
          onChange={(event) => setCategoryId(event.target.value)}
        >
          <NativeSelectOption value="">
            {t('rules.categoryPick')}
          </NativeSelectOption>
          {kinds.map((kind) => (
            <NativeSelectOptGroup
              key={kind}
              label={t(`categories.kind.${kind}`)}
            >
              {categories.data
                ?.filter((category) => category.kind === kind)
                .map(({ id, name }) => (
                  <NativeSelectOption key={id} value={id}>
                    {name}
                  </NativeSelectOption>
                ))}
            </NativeSelectOptGroup>
          ))}
        </NativeSelect>
      </div>

      <fieldset className="grid min-w-0 gap-4">
        <legend className="mb-1 text-sm font-semibold">
          {t('rules.conditions')}
        </legend>
        <p className="text-muted-foreground -mt-2 text-sm">
          {t('rules.conditionsHint')}
        </p>

        <div className="grid gap-2">
          <Label htmlFor="rule-contains">{t('rules.contains')}</Label>
          <Input
            id="rule-contains"
            maxLength={ruleTextMaxLength}
            autoComplete="off"
            aria-describedby="rule-text-hint"
            value={contains}
            onChange={(event) => setContains(event.target.value)}
          />
        </div>
        <div className="grid gap-2">
          <Label htmlFor="rule-starts-with">{t('rules.startsWith')}</Label>
          <Input
            id="rule-starts-with"
            maxLength={ruleTextMaxLength}
            autoComplete="off"
            aria-describedby="rule-text-hint"
            value={startsWith}
            onChange={(event) => setStartsWith(event.target.value)}
          />
          <p id="rule-text-hint" className="text-muted-foreground text-xs">
            {t('rules.textHint')}
          </p>
        </div>

        <div className="grid gap-2">
          <Label htmlFor="rule-document">{t('rules.document')}</Label>
          <Input
            id="rule-document"
            inputMode="numeric"
            autoComplete="off"
            // Room for a CNPJ typed with dots, slash and dash
            maxLength={18}
            aria-describedby="rule-document-hint"
            value={counterpart}
            onChange={(event) => setCounterpart(event.target.value)}
          />
          <p id="rule-document-hint" className="text-muted-foreground text-xs">
            {t('rules.documentHint')}
          </p>
        </div>

        <div className="grid gap-2">
          <Label htmlFor="rule-account">{t('rules.account')}</Label>
          <NativeSelect
            id="rule-account"
            value={accountId}
            onChange={(event) => setAccountId(event.target.value)}
          >
            <NativeSelectOption value="">
              {t('rules.anyAccount')}
            </NativeSelectOption>
            {accounts.data?.map(({ id, name }) => (
              <NativeSelectOption key={id} value={id}>
                {name}
              </NativeSelectOption>
            ))}
          </NativeSelect>
        </div>

        <div
          role="radiogroup"
          aria-label={t('rules.direction')}
          className="bg-muted grid grid-cols-3 gap-1 rounded-lg p-1"
        >
          {directions.map((option) => (
            <label
              key={option}
              className="has-checked:bg-card has-focus-visible:ring-ring rounded-md py-2 text-center text-sm font-medium has-checked:shadow-sm has-focus-visible:ring-2"
            >
              <input
                type="radio"
                name="rule-direction"
                className="sr-only"
                checked={direction === option}
                onChange={() => setDirection(option)}
              />
              {t(`rules.direction.${option || 'both'}`)}
            </label>
          ))}
        </div>

        <div className="grid gap-2">
          <div className="grid grid-cols-2 gap-4">
            <div className="grid gap-2">
              <Label htmlFor="rule-min">{t('rules.minAmount')}</Label>
              <MoneyInput
                id="rule-min"
                className={moneyInputClass}
                aria-describedby="rule-amount-hint"
                cents={minCents}
                onCentsChange={setMinCents}
              />
            </div>
            <div className="grid gap-2">
              <Label htmlFor="rule-max">{t('rules.maxAmount')}</Label>
              <MoneyInput
                id="rule-max"
                className={moneyInputClass}
                aria-describedby="rule-amount-hint"
                cents={maxCents}
                onCentsChange={setMaxCents}
              />
            </div>
          </div>
          <p id="rule-amount-hint" className="text-muted-foreground text-xs">
            {t('rules.amountHint')}
          </p>
        </div>
      </fieldset>
    </EditPanel>
  )
}
