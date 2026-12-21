import { AlertCircle, Plus, RefreshCw } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { errorKey } from '@/api/client'
import { EditPanel } from '@/components/EditPanel'
import { Panel } from '@/components/Panel'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { NativeSelect, NativeSelectOption } from '@/components/ui/native-select'
import { Skeleton } from '@/components/ui/skeleton'
import { useAccounts } from '@/features/accounts/queries'
import { currentDate, formatDate, formatMoney } from '@/lib/format'
import {
  useBankConnections,
  useChooseAccount,
  useCreateConnection,
  useDeleteConnection,
  useSyncConnection,
  useUpdateConnection,
  type BankConnection,
  type ExternalAccount,
} from './queries'

/** The choices of history for a new connection; empty is everything Pluggy has (D-113). */
const histories = ['1', '3', '6', '12', ''] as const

/** The bank connections of Meu Pluggy: add, sync now, and choose what each account becomes (D-113). */
export function BankSection() {
  const { t } = useTranslation()
  const connections = useBankConnections()
  const [editing, setEditing] = useState<BankConnection | 'new' | null>(null)

  if (connections.isPending) {
    return (
      <div role="status" aria-label={t('common.loading')}>
        <Skeleton className="h-40" />
      </div>
    )
  }

  if (connections.isError) {
    return (
      <p role="alert" className="text-destructive">
        {t(errorKey(connections.error))}
      </p>
    )
  }

  const { isConfigured, connections: list } = connections.data

  return (
    <section
      aria-labelledby="bank-title"
      className="bg-card grid gap-4 rounded-xl border p-4"
    >
      <div>
        <h2 id="bank-title" className="mb-1 font-semibold">
          {t('bank.title')}
        </h2>
        <p className="text-muted-foreground text-sm">
          {t(isConfigured ? 'bank.hint' : 'bank.notConfigured')}
        </p>
      </div>

      {list.map((connection) => (
        <ConnectionCard
          key={connection.id}
          connection={connection}
          onEdit={() => setEditing(connection)}
        />
      ))}

      {isConfigured && (
        <Button variant="outline" onClick={() => setEditing('new')}>
          <Plus />
          {t('bank.add')}
        </Button>
      )}

      {editing === 'new' && (
        <NewConnectionPanel onClose={() => setEditing(null)} />
      )}
      {editing && editing !== 'new' && (
        <EditConnectionPanel
          connection={editing}
          onClose={() => setEditing(null)}
        />
      )}
    </section>
  )
}

function ConnectionCard({
  connection,
  onEdit,
}: {
  connection: BankConnection
  onEdit: () => void
}) {
  const { t } = useTranslation()
  const sync = useSyncConnection()
  const lastSynced = connection.lastSyncedAt
    ? new Date(connection.lastSyncedAt).toLocaleString('pt-BR', {
        dateStyle: 'short',
        timeStyle: 'short',
      })
    : null

  return (
    <article
      aria-label={connection.name}
      className="grid gap-3 rounded-lg border p-3"
    >
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <h3 className="truncate font-medium">{connection.name}</h3>
          <p className="text-muted-foreground text-xs">
            {lastSynced
              ? t('bank.lastSynced', { date: lastSynced })
              : t('bank.neverSynced')}
            {' · '}
            {t('bank.expiresOn', {
              date: formatDate(connection.consentExpiresOn),
            })}
          </p>
        </div>
        <Button variant="ghost" size="sm" onClick={onEdit}>
          {t('bank.edit')}
        </Button>
      </div>

      {connection.lastError && (
        <p role="alert" className="text-destructive flex gap-2 text-sm">
          <AlertCircle className="mt-0.5 size-4 shrink-0" />
          {t('bank.failed', { code: connection.lastError })}
        </p>
      )}

      {connection.accounts.length > 0 && (
        <ul className="divide-y">
          {connection.accounts.map((account) => (
            <AccountRow
              key={account.id}
              connectionId={connection.id}
              account={account}
            />
          ))}
        </ul>
      )}

      <Button
        variant="outline"
        size="sm"
        disabled={sync.isPending}
        onClick={() => sync.mutate(connection.id)}
      >
        <RefreshCw className={sync.isPending ? 'animate-spin' : undefined} />
        {t(sync.isPending ? 'bank.syncing' : 'bank.syncNow')}
      </Button>
      {sync.isError && (
        <p role="alert" className="text-destructive text-sm">
          {t(errorKey(sync.error))}
        </p>
      )}
    </article>
  )
}

/** One Pluggy account. A new one waits for the user to create an account, link one or ignore it. */
function AccountRow({
  connectionId,
  account,
}: {
  connectionId: string
  account: ExternalAccount
}) {
  const { t } = useTranslation()
  const accounts = useAccounts()
  const choose = useChooseAccount(connectionId)
  const [isLinking, setIsLinking] = useState(false)
  const linked = accounts.data?.find((item) => item.id === account.accountId)
  const label = account.numberEnd
    ? `${account.name} (${account.numberEnd})`
    : account.name

  return (
    <li className="grid gap-2 py-3">
      <div className="flex items-baseline justify-between gap-3">
        <span className="min-w-0">
          <span className="block truncate text-sm font-medium">{label}</span>
          <span className="text-muted-foreground block text-xs">
            {account.choice === 'linked'
              ? t('bank.linkedTo', { name: linked?.name ?? '…' })
              : t(`bank.choice.${account.choice}`)}
          </span>
        </span>
        <span className="text-sm font-semibold whitespace-nowrap tabular-nums">
          {formatMoney(account.balance, account.currencyCode)}
        </span>
      </div>

      {account.choice !== 'linked' && (
        <div className="flex flex-wrap gap-2">
          <Button
            size="sm"
            disabled={choose.isPending}
            onClick={() =>
              choose.mutate({ externalId: account.id, action: 'create' })
            }
          >
            {t('bank.create')}
          </Button>
          <Button
            size="sm"
            variant="outline"
            disabled={choose.isPending}
            onClick={() => setIsLinking(true)}
          >
            {t('bank.link')}
          </Button>
          {account.choice === 'pending' && (
            <Button
              size="sm"
              variant="ghost"
              disabled={choose.isPending}
              onClick={() =>
                choose.mutate({ externalId: account.id, action: 'ignore' })
              }
            >
              {t('bank.ignore')}
            </Button>
          )}
        </div>
      )}
      {choose.isPending && (
        <p role="status" className="text-muted-foreground text-xs">
          {t('bank.importing')}
        </p>
      )}
      {choose.isError && !isLinking && (
        <p role="alert" className="text-destructive text-sm">
          {t(errorKey(choose.error))}
        </p>
      )}

      {isLinking && (
        <LinkPanel
          account={account}
          isPending={choose.isPending}
          error={choose.error}
          onLink={(accountId) =>
            choose.mutate(
              { externalId: account.id, action: 'link', accountId },
              { onSuccess: () => setIsLinking(false) },
            )
          }
          onClose={() => setIsLinking(false)}
        />
      )}
    </li>
  )
}

/** Only accounts of the same currency that no other Pluggy account feeds, or the transactions would arrive twice. */
function LinkPanel({
  account,
  isPending,
  error,
  onLink,
  onClose,
}: {
  account: ExternalAccount
  isPending: boolean
  error: unknown
  onLink: (accountId: string) => void
  onClose: () => void
}) {
  const { t } = useTranslation()
  const accounts = useAccounts()
  const connections = useBankConnections()
  const taken = new Set(
    connections.data?.connections.flatMap((connection) =>
      connection.accounts.flatMap((item) =>
        item.accountId && item.id !== account.id ? [item.accountId] : [],
      ),
    ),
  )
  const options = (accounts.data ?? []).filter(
    (item) => item.currencyCode === account.currencyCode && !taken.has(item.id),
  )
  const [target, setTarget] = useState('')

  return (
    <Panel
      title={t('bank.linkTitle', { name: account.name })}
      onClose={onClose}
    >
      <form
        className="grid gap-5"
        onSubmit={(event) => {
          event.preventDefault()
          if (target) onLink(target)
        }}
      >
        <p className="text-muted-foreground text-sm">{t('bank.linkHint')}</p>
        {options.length === 0 ? (
          <p className="text-sm">{t('bank.linkEmpty')}</p>
        ) : (
          <div className="grid gap-2">
            <Label htmlFor="link-account">{t('bank.linkAccount')}</Label>
            <NativeSelect
              id="link-account"
              data-autofocus
              required
              value={target}
              onChange={(event) => setTarget(event.target.value)}
            >
              <NativeSelectOption value="">
                {t('bank.linkPick')}
              </NativeSelectOption>
              {options.map((item) => (
                <NativeSelectOption key={item.id} value={item.id}>
                  {item.name}
                </NativeSelectOption>
              ))}
            </NativeSelect>
          </div>
        )}
        {error != null && (
          <p role="alert" className="text-destructive text-sm">
            {t(errorKey(error))}
          </p>
        )}
        <Button type="submit" size="lg" disabled={isPending || !target}>
          {t(isPending ? 'bank.importing' : 'bank.link')}
        </Button>
      </form>
    </Panel>
  )
}

/** Today plus 12 months, as the authorization of Open Finance lasts a year (D-113). */
function inOneYear(): string {
  const [year, month, day] = currentDate().split('-')
  // 29 February does not exist next year
  return `${Number(year) + 1}-${month}-${month === '02' && day === '29' ? '28' : day}`
}

function NewConnectionPanel({ onClose }: { onClose: () => void }) {
  const { t } = useTranslation()
  const create = useCreateConnection()
  const [name, setName] = useState('')
  const [itemId, setItemId] = useState('')
  const [consentExpiresOn, setConsentExpiresOn] = useState(inOneYear)
  const [history, setHistory] = useState<(typeof histories)[number]>('12')

  return (
    <EditPanel
      title={t('bank.add')}
      onClose={onClose}
      onSave={() =>
        create.mutate(
          {
            name,
            itemId: itemId.trim(),
            consentExpiresOn,
            historyMonths: history === '' ? null : Number(history),
          },
          { onSuccess: onClose },
        )
      }
      isPending={create.isPending}
      error={create.error}
    >
      <p className="text-muted-foreground text-sm">{t('bank.addHint')}</p>
      <div className="grid gap-2">
        <Label htmlFor="bank-name">{t('common.name')}</Label>
        <Input
          id="bank-name"
          data-autofocus
          required
          maxLength={40}
          placeholder={t('bank.namePlaceholder')}
          value={name}
          onChange={(event) => setName(event.target.value)}
        />
      </div>
      <div className="grid gap-2">
        <Label htmlFor="bank-item">{t('bank.itemId')}</Label>
        <Input
          id="bank-item"
          required
          maxLength={64}
          autoComplete="off"
          spellCheck={false}
          value={itemId}
          onChange={(event) => setItemId(event.target.value)}
        />
      </div>
      <ExpiryField value={consentExpiresOn} onChange={setConsentExpiresOn} />
      <div className="grid gap-2">
        <Label htmlFor="bank-history">{t('bank.history')}</Label>
        <NativeSelect
          id="bank-history"
          value={history}
          onChange={(event) =>
            setHistory(event.target.value as (typeof histories)[number])
          }
        >
          {histories.map((option) => (
            <NativeSelectOption key={option} value={option}>
              {option === ''
                ? t('bank.historyAll')
                : t('bank.historyMonths', { count: Number(option) })}
            </NativeSelectOption>
          ))}
        </NativeSelect>
      </div>
      {create.isPending && (
        <p role="status" className="text-muted-foreground text-sm">
          {t('bank.syncing')}
        </p>
      )}
    </EditPanel>
  )
}

function EditConnectionPanel({
  connection,
  onClose,
}: {
  connection: BankConnection
  onClose: () => void
}) {
  const { t } = useTranslation()
  const update = useUpdateConnection(connection.id)
  const remove = useDeleteConnection()
  const [name, setName] = useState(connection.name)
  const [consentExpiresOn, setConsentExpiresOn] = useState(
    connection.consentExpiresOn,
  )

  return (
    <EditPanel
      title={t('bank.edit')}
      onClose={onClose}
      onSave={() =>
        update.mutate({ name, consentExpiresOn }, { onSuccess: onClose })
      }
      onDelete={() => remove.mutate(connection.id, { onSuccess: onClose })}
      deleteHint={t('bank.deleteHint')}
      isPending={update.isPending || remove.isPending}
      error={remove.error ?? update.error}
    >
      <div className="grid gap-2">
        <Label htmlFor="bank-name">{t('common.name')}</Label>
        <Input
          id="bank-name"
          data-autofocus
          required
          maxLength={40}
          value={name}
          onChange={(event) => setName(event.target.value)}
        />
      </div>
      <ExpiryField value={consentExpiresOn} onChange={setConsentExpiresOn} />
    </EditPanel>
  )
}

/** Pluggy does not tell when the authorization ends (D-111), so the user keeps the date. */
function ExpiryField({
  value,
  onChange,
}: {
  value: string
  onChange: (value: string) => void
}) {
  const { t } = useTranslation()
  return (
    <div className="grid gap-2">
      <Label htmlFor="bank-expiry">{t('bank.consentExpiresOn')}</Label>
      <Input
        id="bank-expiry"
        type="date"
        required
        value={value}
        onChange={(event) => onChange(event.target.value)}
      />
      <p className="text-muted-foreground text-xs">{t('bank.consentHint')}</p>
    </div>
  )
}
