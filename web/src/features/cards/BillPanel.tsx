import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { errorKey, type Schemas } from '@/api/client'
import { MoneyInput } from '@/components/MoneyInput'
import { Panel } from '@/components/Panel'
import { Button } from '@/components/ui/button'
import { Label } from '@/components/ui/label'
import { NativeSelect, NativeSelectOption } from '@/components/ui/native-select'
import { Skeleton } from '@/components/ui/skeleton'
import { useAccounts } from '@/features/accounts/queries'
import { currentDate, formatDate, formatMoney } from '@/lib/format'
import { useBillTransactions, usePayBill } from './queries'

interface BillPanelProps {
  bill: Schemas['BillResponse']
  currency: string
  onClose: () => void
}

export function BillPanel({ bill, currency, onClose }: BillPanelProps) {
  const { t } = useTranslation()
  const transactions = useBillTransactions(bill.id)
  const toPay = Math.round((bill.total - bill.paid) * 100)

  return (
    <Panel title={t(`cards.status.${bill.status}`)} onClose={onClose}>
      <p className="font-display text-3xl font-bold tabular-nums">
        {formatMoney(bill.total, currency)}
      </p>
      <p className="text-muted-foreground mb-4 text-sm">
        {t(
          bill.status === 'closed' || bill.status === 'paid'
            ? 'cards.datesClosed'
            : 'cards.dates',
          {
            closing: formatDate(bill.closingDate),
            due: formatDate(bill.dueDate),
          },
        )}
        {bill.paid > 0 &&
          ` · ${t('cards.paid', { paid: formatMoney(bill.paid, currency) })}`}
      </p>

      {bill.status !== 'future' && toPay > 0 && (
        <PaymentForm
          billId={bill.id}
          toPay={toPay}
          currency={currency}
          onDone={onClose}
        />
      )}

      {transactions.isError ? (
        <p role="alert" className="text-destructive text-sm">
          {t(errorKey(transactions.error))}
        </p>
      ) : transactions.isPending ? (
        <Skeleton className="h-32" />
      ) : (
        <ul className="divide-y">
          {transactions.data.items.map((item) => (
            <li
              key={item.id}
              className="flex justify-between gap-3 py-2 text-sm"
            >
              <span className="min-w-0">
                <span className="block truncate font-medium">
                  {item.description}
                  {item.installmentNumber &&
                    ` (${item.installmentNumber}/${item.installmentCount})`}
                </span>
                <span className="text-muted-foreground text-xs">
                  {formatDate(item.date)}
                </span>
              </span>
              <span
                className={`whitespace-nowrap tabular-nums ${item.amount > 0 ? 'text-income' : ''}`}
              >
                {item.amount > 0 && '+'}
                {formatMoney(Math.abs(item.amount), currency)}
              </span>
            </li>
          ))}
        </ul>
      )}
    </Panel>
  )
}

interface PaymentFormProps {
  billId: string
  toPay: number
  currency: string
  onDone: () => void
}

/** Starts with what is missing, and accepts less for a partial payment. */
function PaymentForm({ billId, toPay, currency, onDone }: PaymentFormProps) {
  const { t } = useTranslation()
  const accounts = useAccounts()
  const pay = usePayBill(billId)
  const [cents, setCents] = useState(toPay)
  const [chosenId, setChosenId] = useState<string | null>(null)
  const options =
    accounts.data?.filter(({ type }) => type !== 'creditCard') ?? []
  const fromAccountId = chosenId ?? options[0]?.id

  return (
    <form
      className="bg-muted mb-4 grid gap-3 rounded-xl p-4"
      onSubmit={(event) => {
        event.preventDefault()
        if (fromAccountId) {
          pay.mutate(
            {
              fromAccountId,
              amount: cents / 100,
              date: currentDate(),
              description: t('cards.paymentDescription'),
            },
            { onSuccess: onDone },
          )
        }
      }}
    >
      <div className="grid grid-cols-2 gap-3">
        <div className="grid gap-1.5">
          <Label htmlFor="payment">{t('quick.amount')}</Label>
          <MoneyInput
            id="payment"
            className="border-input focus-visible:ring-ring h-9 w-full rounded-md border bg-transparent px-3 text-sm tabular-nums outline-none focus-visible:ring-2"
            cents={cents}
            onCentsChange={setCents}
            currency={currency}
          />
        </div>
        <div className="grid gap-1.5">
          <Label htmlFor="from-account">{t('cards.payFrom')}</Label>
          <NativeSelect
            id="from-account"
            className="w-full"
            value={fromAccountId}
            onChange={(event) => setChosenId(event.target.value)}
          >
            {options.map(({ id, name }) => (
              <NativeSelectOption key={id} value={id}>
                {name}
              </NativeSelectOption>
            ))}
          </NativeSelect>
        </div>
      </div>
      {pay.isError && (
        <p role="alert" className="text-destructive text-sm">
          {t(errorKey(pay.error))}
        </p>
      )}
      <Button
        type="submit"
        disabled={cents === 0 || !fromAccountId || pay.isPending}
      >
        {t('cards.registerPayment')}
      </Button>
      <p className="text-muted-foreground text-xs">{t('cards.paymentHint')}</p>
    </form>
  )
}
