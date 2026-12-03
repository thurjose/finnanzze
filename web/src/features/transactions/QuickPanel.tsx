import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { api, errorKey, read } from '@/api/client'
import { MoneyInput } from '@/components/MoneyInput'
import { Panel } from '@/components/Panel'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { NativeSelect, NativeSelectOption } from '@/components/ui/native-select'
import { useAccounts } from '@/features/accounts/queries'
import { CategoryIcon } from '@/features/categories/CategoryIcon'
import {
  useCategories,
  useFrequentCategories,
} from '@/features/categories/queries'
import { currentDate, formatMoney } from '@/lib/format'
import { KindPicker } from './KindPicker'
import { useCreateInstallments } from '@/features/cards/queries'
import { useCreateTransaction } from './queries'

const lastAccountKey = 'finnanzze.lastAccount'
const visibleCategories = 6
const maxInstallments = 24

/** Amount first, then category, then save. Account and date are already filled in (D-028). */
export function QuickPanel({ onClose }: { onClose: () => void }) {
  const { t } = useTranslation()
  const accounts = useAccounts()
  const categories = useCategories()
  const frequent = useFrequentCategories()
  const create = useCreateTransaction()
  const createInstallments = useCreateInstallments()

  const [cents, setCents] = useState(0)
  const [installments, setInstallments] = useState(1)
  const [isIncome, setIsIncome] = useState(false)
  const [categoryId, setCategoryId] = useState<string | null>(null)
  const [description, setDescription] = useState('')
  const [date, setDate] = useState(currentDate)
  const [chosenAccountId, setChosenAccountId] = useState(() =>
    localStorage.getItem(lastAccountKey),
  )
  const [showAll, setShowAll] = useState(false)
  const [showMore, setShowMore] = useState(false)
  const [showText, setShowText] = useState(false)

  const account =
    accounts.data?.find(({ id }) => id === chosenAccountId) ??
    accounts.data?.[0]
  const kind = isIncome ? 'income' : 'expense'
  const canSplit = account?.type === 'creditCard' && !isIncome
  const error = create.error ?? createInstallments.error
  const isPending = create.isPending || createInstallments.isPending
  const rank = new Map(frequent.data?.map((id, index) => [id, index]))
  const options = (categories.data ?? [])
    .filter((category) => category.kind === kind)
    .sort(
      (a, b) =>
        (rank.get(a.id) ?? Infinity) - (rank.get(b.id) ?? Infinity) || 0,
    )
  const shown = showAll ? options : options.slice(0, visibleCategories)

  function changeKind(income: boolean) {
    setIsIncome(income)
    setCategoryId(null)
  }

  function save() {
    if (!account) {
      return
    }

    const categoryName = options.find(({ id }) => id === categoryId)?.name
    const common = {
      accountId: account.id,
      categoryId,
      date,
      description:
        description.trim() ||
        categoryName ||
        t(isIncome ? 'quick.income' : 'quick.expense'),
    }
    const onSuccess = () => {
      localStorage.setItem(lastAccountKey, account.id)
      onClose()
    }

    if (canSplit && installments > 1) {
      createInstallments.mutate(
        { ...common, total: cents / 100, count: installments },
        { onSuccess },
      )
    } else {
      create.mutate(
        { ...common, amount: (isIncome ? cents : -cents) / 100 },
        { onSuccess },
      )
    }
  }

  return (
    <Panel title={t('quick.title')} onClose={onClose}>
      {accounts.data?.length === 0 ? (
        <div className="grid gap-4">
          <p className="text-muted-foreground">{t('quick.noAccount')}</p>
          <Button asChild size="lg">
            <Link to="/accounts" onClick={onClose}>
              {t('accounts.new')}
            </Link>
          </Button>
        </div>
      ) : showText ? (
        <QuickText
          onBack={() => setShowText(false)}
          onRead={(entry) => {
            changeKind(entry.amount > 0)
            setCents(Math.round(Math.abs(entry.amount) * 100))
            setDescription(entry.description)
            setShowMore(true)
            setShowText(false)
          }}
        />
      ) : (
        <form
          className="grid gap-5"
          onSubmit={(event) => {
            event.preventDefault()
            save()
          }}
        >
          <KindPicker isIncome={isIncome} onChange={changeKind} />

          <div>
            <Label
              htmlFor="amount"
              className="text-muted-foreground justify-center"
            >
              {t('quick.amount')}
            </Label>
            <MoneyInput
              id="amount"
              data-autofocus
              className={`font-display w-full bg-transparent py-1 text-center text-4xl font-bold tabular-nums outline-none ${isIncome ? 'text-income' : ''}`}
              cents={cents}
              onCentsChange={setCents}
              currency={account?.currencyCode}
            />
          </div>

          <div
            role="radiogroup"
            aria-label={t('quick.category')}
            className="grid grid-cols-3 gap-2"
          >
            {shown.map((category) => (
              <label
                key={category.id}
                className="has-checked:border-primary has-checked:bg-accent has-focus-visible:ring-ring grid justify-items-center gap-1 rounded-xl border p-2 text-center text-xs has-focus-visible:ring-2"
              >
                <input
                  type="radio"
                  name="category"
                  className="sr-only"
                  checked={categoryId === category.id}
                  onChange={() => setCategoryId(category.id)}
                />
                <CategoryIcon category={category} />
                {category.name}
              </label>
            ))}
          </div>
          {options.length > visibleCategories && !showAll && (
            <Button
              type="button"
              variant="ghost"
              size="sm"
              onClick={() => setShowAll(true)}
            >
              {t('quick.allCategories')}
            </Button>
          )}

          {canSplit && (
            <div className="grid gap-2">
              <Label htmlFor="installments">{t('quick.installments')}</Label>
              <NativeSelect
                id="installments"
                className="w-full"
                value={installments}
                onChange={(event) =>
                  setInstallments(Number(event.target.value))
                }
              >
                {Array.from(
                  { length: maxInstallments },
                  (_, index) => index + 1,
                ).map((count) => (
                  <NativeSelectOption key={count} value={count}>
                    {count === 1
                      ? t('quick.inFull')
                      : t('cards.installmentsOf', {
                          count,
                          amount: formatMoney(
                            Math.floor(cents / count) / 100,
                            account?.currencyCode,
                          ),
                        })}
                  </NativeSelectOption>
                ))}
              </NativeSelect>
            </div>
          )}

          {showMore && (
            <div className="grid gap-4">
              <div className="grid gap-2">
                <Label htmlFor="description">{t('quick.description')}</Label>
                <Input
                  id="description"
                  maxLength={200}
                  value={description}
                  onChange={(event) => setDescription(event.target.value)}
                />
              </div>
              <div className="grid gap-2">
                <Label htmlFor="account">{t('quick.account')}</Label>
                <NativeSelect
                  id="account"
                  className="w-full"
                  value={account?.id}
                  onChange={(event) => setChosenAccountId(event.target.value)}
                >
                  {accounts.data?.map(({ id, name }) => (
                    <NativeSelectOption key={id} value={id}>
                      {name}
                    </NativeSelectOption>
                  ))}
                </NativeSelect>
              </div>
              <div className="grid gap-2">
                <Label htmlFor="date">{t('quick.date')}</Label>
                <Input
                  id="date"
                  type="date"
                  required
                  value={date}
                  onChange={(event) => setDate(event.target.value)}
                />
              </div>
            </div>
          )}

          {error && (
            <p role="alert" className="text-destructive text-sm">
              {t(errorKey(error))}
            </p>
          )}

          <div className="flex justify-center gap-2">
            {!showMore && (
              <Button
                type="button"
                variant="ghost"
                size="sm"
                onClick={() => setShowMore(true)}
              >
                {t('quick.moreFields')}
              </Button>
            )}
            <Button
              type="button"
              variant="ghost"
              size="sm"
              onClick={() => setShowText(true)}
            >
              {t('quick.text')}
            </Button>
          </div>
          <Button
            type="submit"
            size="lg"
            disabled={cents === 0 || !account || isPending}
          >
            {t('common.save')}
          </Button>
        </form>
      )}
    </Panel>
  )
}

interface QuickTextProps {
  onBack: () => void
  onRead: (entry: { amount: number; description: string }) => void
}

/** Reads "ifood 48,90" and fills in the form, where the user confirms. */
function QuickText({ onBack, onRead }: QuickTextProps) {
  const { t } = useTranslation()
  const [value, setValue] = useState('')
  const parse = useMutation({
    mutationFn: () =>
      read(api.POST('/api/quick-text', { body: { text: value } })),
    onSuccess: onRead,
  })

  return (
    <form
      className="grid gap-4"
      onSubmit={(event) => {
        event.preventDefault()
        parse.mutate()
      }}
    >
      <div className="grid gap-2">
        <Label htmlFor="quick-text">{t('quick.textLabel')}</Label>
        <Input
          id="quick-text"
          autoFocus
          required
          maxLength={200}
          autoComplete="off"
          placeholder="ifood 48,90"
          className="h-11"
          aria-describedby="quick-text-hint"
          value={value}
          onChange={(event) => setValue(event.target.value)}
        />
        <p id="quick-text-hint" className="text-muted-foreground text-sm">
          {t('quick.textHint')}
        </p>
      </div>
      {parse.isError && (
        <p role="alert" className="text-destructive text-sm">
          {t(errorKey(parse.error))}
        </p>
      )}
      <div className="grid grid-cols-2 gap-2">
        <Button type="button" size="lg" variant="outline" onClick={onBack}>
          {t('common.back')}
        </Button>
        <Button type="submit" size="lg" disabled={parse.isPending}>
          {t('quick.textRead')}
        </Button>
      </div>
    </form>
  )
}
