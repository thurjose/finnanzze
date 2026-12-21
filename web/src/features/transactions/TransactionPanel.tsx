import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { Schemas } from '@/api/client'
import { EditPanel } from '@/components/EditPanel'
import { MoneyInput } from '@/components/MoneyInput'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { NativeSelect, NativeSelectOption } from '@/components/ui/native-select'
import { useCategories } from '@/features/categories/queries'
import { formatMoney } from '@/lib/format'
import { AlwaysUseOffer } from './AlwaysUseOffer'
import { InstallmentBox } from './InstallmentBox'
import { KindPicker } from './KindPicker'
import {
  useDeleteTransaction,
  useUndoTransfer,
  useUpdateTransaction,
} from './queries'

interface TransactionPanelProps {
  transaction: Schemas['TransactionResponse']
  account?: Schemas['AccountResponse']
  onClose: () => void
}

export function TransactionPanel({
  transaction,
  account,
  onClose,
}: TransactionPanelProps) {
  const { t } = useTranslation()
  const categories = useCategories()
  const update = useUpdateTransaction(transaction.id)
  const remove = useDeleteTransaction(transaction.id)
  const undoTransfer = useUndoTransfer()

  const [cents, setCents] = useState(
    Math.round(Math.abs(transaction.amount) * 100),
  )
  const [isIncome, setIsIncome] = useState(transaction.amount > 0)
  const [categoryId, setCategoryId] = useState(transaction.categoryId)
  const [description, setDescription] = useState(transaction.description)
  const [date, setDate] = useState(transaction.date)
  // After a change of category is saved, the panel asks whether it becomes a rule (D-065)
  const [offer, setOffer] = useState<{
    category: Schemas['CategoryResponse']
    description: string
  } | null>(null)

  const { transferId, installmentPurchaseId } = transaction
  const options = categories.data?.filter(
    ({ kind }) => kind === (isIncome ? 'income' : 'expense'),
  )

  if (offer) {
    return (
      <AlwaysUseOffer
        category={offer.category}
        description={offer.description}
        onClose={onClose}
      />
    )
  }

  return (
    <EditPanel
      title={t(transferId ? 'transactions.transfer' : 'transactions.edit')}
      onClose={onClose}
      onSave={() =>
        update.mutate(
          {
            categoryId,
            amount: (isIncome ? cents : -cents) / 100,
            date,
            description,
          },
          {
            onSuccess: () => {
              const category =
                categoryId !== transaction.categoryId &&
                categories.data?.find(({ id }) => id === categoryId)
              if (category) {
                setOffer({ category, description })
              } else {
                onClose()
              }
            },
          },
        )
      }
      onDelete={
        installmentPurchaseId
          ? undefined
          : () => remove.mutate(undefined, { onSuccess: onClose })
      }
      deleteHint={transferId ? t('transactions.deleteTransferHint') : undefined}
      isPending={update.isPending || remove.isPending || undoTransfer.isPending}
      error={remove.error ?? undoTransfer.error ?? update.error}
    >
      {installmentPurchaseId && (
        <InstallmentBox
          transaction={transaction}
          account={account}
          onDeleted={onClose}
        />
      )}
      {transferId ? (
        <div className="bg-muted grid justify-items-center gap-2 rounded-xl p-4 text-center">
          <p className="font-display text-2xl font-bold tabular-nums">
            {formatMoney(Math.abs(transaction.amount), account?.currencyCode)}
          </p>
          <p className="text-muted-foreground text-sm">
            {t('transactions.transferHint')}
          </p>
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={undoTransfer.isPending}
            onClick={() =>
              undoTransfer.mutate(transferId, { onSuccess: onClose })
            }
          >
            {t('transactions.undoTransfer')}
          </Button>
        </div>
      ) : (
        <>
          {!installmentPurchaseId && (
            <>
              <KindPicker
                isIncome={isIncome}
                onChange={(income) => {
                  setIsIncome(income)
                  setCategoryId(null)
                }}
              />
              <div>
                <Label
                  htmlFor="amount"
                  className="text-muted-foreground justify-center"
                >
                  {t('quick.amount')}
                </Label>
                <MoneyInput
                  id="amount"
                  className={`font-display w-full bg-transparent py-1 text-center text-3xl font-bold tabular-nums outline-none ${isIncome ? 'text-income' : ''}`}
                  cents={cents}
                  onCentsChange={setCents}
                  currency={account?.currencyCode}
                />
              </div>
            </>
          )}
          <div className="grid gap-2">
            <Label htmlFor="category">{t('quick.category')}</Label>
            <NativeSelect
              id="category"
              className="w-full"
              value={categoryId ?? ''}
              onChange={(event) => setCategoryId(event.target.value || null)}
            >
              <NativeSelectOption value="">
                {t('transactions.noCategory')}
              </NativeSelectOption>
              {options?.map(({ id, name }) => (
                <NativeSelectOption key={id} value={id}>
                  {name}
                </NativeSelectOption>
              ))}
            </NativeSelect>
          </div>
        </>
      )}
      <div className="grid gap-2">
        <Label htmlFor="description">{t('quick.description')}</Label>
        <Input
          id="description"
          required
          maxLength={200}
          value={description}
          onChange={(event) => setDescription(event.target.value)}
        />
      </div>
      <div className="grid gap-2">
        <Label htmlFor="date">{t('quick.date')}</Label>
        <Input
          id="date"
          type="date"
          required
          disabled={installmentPurchaseId !== null}
          value={date}
          onChange={(event) => setDate(event.target.value)}
        />
      </div>
      <p className="text-muted-foreground text-sm">
        {t('quick.account')}: {account?.name}
      </p>
    </EditPanel>
  )
}
