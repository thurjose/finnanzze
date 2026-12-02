import { CreditCard, Landmark, PiggyBank, Wallet } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { Schemas } from '@/api/client'
import { EditPanel } from '@/components/EditPanel'
import { ListPage, ListRow } from '@/components/ListPage'
import { MoneyInput } from '@/components/MoneyInput'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { NativeSelect, NativeSelectOption } from '@/components/ui/native-select'
import { formatMoney } from '@/lib/format'
import { useAccounts, useDeleteAccount, useSaveAccount } from './queries'

type Account = Schemas['AccountResponse']

const icons = {
  checking: Landmark,
  savings: PiggyBank,
  cash: Wallet,
  creditCard: CreditCard,
}
const types = ['checking', 'savings', 'cash', 'creditCard'] as const
const currencies = ['BRL', 'USD', 'EUR'] as const

export function AccountsPage() {
  const { t } = useTranslation()
  const accounts = useAccounts()
  const [editing, setEditing] = useState<Account | 'new' | null>(null)

  return (
    <>
      <ListPage
        title={t('accounts.title')}
        newLabel={t('accounts.new')}
        onNew={() => setEditing('new')}
        query={accounts}
      >
        {accounts.data?.length === 0 ? (
          <p className="text-muted-foreground py-12 text-center">
            {t('accounts.empty')}
          </p>
        ) : (
          <ul className="bg-card divide-y rounded-xl border px-4">
            {accounts.data?.map((account) => {
              const Icon = icons[account.type]
              return (
                <ListRow key={account.id} onClick={() => setEditing(account)}>
                  <span className="bg-muted text-muted-foreground grid size-9 shrink-0 place-items-center rounded-lg">
                    <Icon className="size-4" />
                  </span>
                  <span className="min-w-0 flex-1">
                    <span className="block truncate text-sm font-medium">
                      {account.name}
                    </span>
                    <span className="text-muted-foreground block text-xs">
                      {t(`accounts.type.${account.type}`)}
                    </span>
                  </span>
                  <span className="text-sm font-semibold whitespace-nowrap tabular-nums">
                    {formatMoney(account.balance, account.currencyCode)}
                  </span>
                </ListRow>
              )
            })}
          </ul>
        )}
      </ListPage>
      {editing && (
        <AccountPanel
          account={editing === 'new' ? undefined : editing}
          onClose={() => setEditing(null)}
        />
      )}
    </>
  )
}

function AccountPanel({
  account,
  onClose,
}: {
  account?: Account
  onClose: () => void
}) {
  const { t } = useTranslation()
  const save = useSaveAccount(account?.id)
  const remove = useDeleteAccount()
  const [name, setName] = useState(account?.name ?? '')
  const [type, setType] = useState(account?.type ?? 'checking')
  const [currencyCode, setCurrencyCode] = useState(
    account?.currencyCode ?? 'BRL',
  )
  const [cents, setCents] = useState(
    Math.round(Math.abs(account?.openingBalance ?? 0) * 100),
  )
  const [isNegative, setIsNegative] = useState(
    (account?.openingBalance ?? 0) < 0,
  )

  return (
    <EditPanel
      title={t(account ? 'accounts.edit' : 'accounts.new')}
      onClose={onClose}
      onSave={() =>
        save.mutate(
          {
            name,
            type,
            currencyCode,
            openingBalance:
              cents === 0 ? 0 : (isNegative ? -cents : cents) / 100,
          },
          { onSuccess: onClose },
        )
      }
      onDelete={
        account && (() => remove.mutate(account.id, { onSuccess: onClose }))
      }
      deleteHint={t('accounts.deleteHint')}
      isPending={save.isPending || remove.isPending}
      error={remove.error ?? save.error}
    >
      <div className="grid gap-2">
        <Label htmlFor="name">{t('common.name')}</Label>
        <Input
          id="name"
          data-autofocus
          required
          maxLength={80}
          value={name}
          onChange={(event) => setName(event.target.value)}
        />
      </div>
      {!account && (
        <div className="grid grid-cols-2 gap-4">
          <div className="grid gap-2">
            <Label htmlFor="type">{t('accounts.type')}</Label>
            <NativeSelect
              id="type"
              className="w-full"
              value={type}
              onChange={(event) =>
                setType(event.target.value as Account['type'])
              }
            >
              {types.map((option) => (
                <NativeSelectOption key={option} value={option}>
                  {t(`accounts.type.${option}`)}
                </NativeSelectOption>
              ))}
            </NativeSelect>
          </div>
          <div className="grid gap-2">
            <Label htmlFor="currency">{t('accounts.currency')}</Label>
            <NativeSelect
              id="currency"
              className="w-full"
              value={currencyCode}
              onChange={(event) => setCurrencyCode(event.target.value)}
            >
              {currencies.map((option) => (
                <NativeSelectOption key={option}>{option}</NativeSelectOption>
              ))}
            </NativeSelect>
          </div>
        </div>
      )}
      <div className="grid gap-2">
        <Label htmlFor="opening-balance">{t('accounts.openingBalance')}</Label>
        <MoneyInput
          id="opening-balance"
          className="border-input focus-visible:ring-ring h-9 rounded-md border bg-transparent px-3 tabular-nums outline-none focus-visible:ring-2"
          aria-describedby="opening-balance-hint"
          cents={cents}
          onCentsChange={setCents}
          currency={currencyCode}
        />
        <p id="opening-balance-hint" className="text-muted-foreground text-sm">
          {t('accounts.openingBalanceHint')}
        </p>
        <label className="flex items-center gap-3 text-sm">
          <input
            type="checkbox"
            className="accent-primary size-4"
            checked={isNegative}
            onChange={(event) => setIsNegative(event.target.checked)}
          />
          {t('accounts.negative')}
        </label>
      </div>
    </EditPanel>
  )
}
