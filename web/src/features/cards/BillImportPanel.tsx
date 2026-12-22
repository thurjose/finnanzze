import { FileText } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError, errorKey, type Schemas } from '@/api/client'
import { Panel } from '@/components/Panel'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { formatDate, formatMoney } from '@/lib/format'
import {
  useBillPreview,
  useConfirmBillImport,
  type BillPreview,
} from './queries'

type Status = Schemas['BillLineStatus']

/** The order the counts show in: what changes first, then what stays. */
const statuses: Status[] = [
  'new',
  'manual',
  'installment',
  'ambiguous',
  'imported',
]

/** Ambiguous lines go to the review, so they stand out; the others are information. */
const statusStyle: Record<Status, string> = {
  new: 'bg-primary/10 text-primary',
  manual: 'bg-muted text-foreground',
  installment: 'bg-muted text-foreground',
  ambiguous: 'bg-warning-soft text-warning',
  imported: 'bg-muted text-muted-foreground',
}

interface BillImportPanelProps {
  accountId: string
  currency: string
  onClose: () => void
}

/**
 * Imports the PDF of a bill in three steps (D-116): choose the file, see what each line becomes, and see what was
 * saved. Nothing is saved before the confirmation, and the file is never kept.
 */
export function BillImportPanel({
  accountId,
  currency,
  onClose,
}: BillImportPanelProps) {
  const { t } = useTranslation()
  const preview = useBillPreview(accountId)
  const confirm = useConfirmBillImport(accountId)

  return (
    <Panel title={t('billImport.title')} onClose={onClose}>
      {confirm.data ? (
        <Result result={confirm.data} onClose={onClose} />
      ) : preview.data ? (
        <Preview
          preview={preview.data}
          currency={currency}
          isPending={confirm.isPending}
          error={confirm.error}
          onBack={() => {
            preview.reset()
            confirm.reset()
          }}
          onConfirm={() =>
            confirm.mutate(preview.data.lines.map(({ line }) => line))
          }
        />
      ) : (
        <ChooseFile
          isPending={preview.isPending}
          error={preview.error}
          onRead={(file, password) => preview.mutate({ file, password })}
        />
      )}
    </Panel>
  )
}

function ChooseFile({
  isPending,
  error,
  onRead,
}: {
  isPending: boolean
  error: unknown
  onRead: (file: File, password: string) => void
}) {
  const { t } = useTranslation()
  const [file, setFile] = useState<File | null>(null)
  const [password, setPassword] = useState('')
  const asksPassword =
    error instanceof ApiError &&
    ['bill_import.password_required', 'bill_import.wrong_password'].includes(
      error.message,
    )

  return (
    <form
      className="grid gap-5"
      onSubmit={(event) => {
        event.preventDefault()
        if (file) onRead(file, password)
      }}
    >
      <p className="text-muted-foreground text-sm">{t('billImport.hint')}</p>
      <div className="grid gap-2">
        <Label htmlFor="bill-file">{t('billImport.file')}</Label>
        <Input
          id="bill-file"
          data-autofocus
          type="file"
          accept="application/pdf,.pdf"
          onChange={(event) => setFile(event.target.files?.[0] ?? null)}
        />
      </div>
      <div className="grid gap-2">
        <Label htmlFor="bill-password">{t('billImport.password')}</Label>
        <Input
          id="bill-password"
          type="password"
          autoComplete="off"
          aria-invalid={asksPassword || undefined}
          value={password}
          onChange={(event) => setPassword(event.target.value)}
        />
        <p className="text-muted-foreground text-xs">
          {t('billImport.passwordHint')}
        </p>
      </div>
      {error != null && (
        <p role="alert" className="text-destructive text-sm">
          {t(errorKey(error))}
        </p>
      )}
      <Button type="submit" size="lg" disabled={isPending || !file}>
        <FileText />
        {t(isPending ? 'billImport.reading' : 'billImport.read')}
      </Button>
    </form>
  )
}

function Preview({
  preview,
  currency,
  isPending,
  error,
  onBack,
  onConfirm,
}: {
  preview: BillPreview
  currency: string
  isPending: boolean
  error: unknown
  onBack: () => void
  onConfirm: () => void
}) {
  const { t } = useTranslation()
  const counts = statuses
    .map((status) => ({
      status,
      count: preview.lines.filter((line) => line.status === status).length,
    }))
    .filter(({ count }) => count > 0)
  const toSave = preview.lines.filter(({ status }) => status !== 'imported')

  return (
    <div className="grid gap-4">
      <div>
        <p className="text-muted-foreground text-sm">
          {t('billImport.due', { date: formatDate(preview.dueDate) })}
        </p>
        <p className="font-display text-3xl font-bold tabular-nums">
          {formatMoney(preview.total, currency)}
        </p>
        {/* The printed total is in a picture of the PDF, so the user compares it (D-116) */}
        <p className="text-muted-foreground text-sm">
          {t('billImport.compare')}
        </p>
      </div>

      <ul className="flex flex-wrap gap-2" aria-label={t('billImport.summary')}>
        {counts.map(({ status, count }) => (
          <li
            key={status}
            className={`rounded-full px-2.5 py-1 text-xs font-medium ${statusStyle[status]}`}
          >
            {t(`billImport.count.${status}`, { count })}
          </li>
        ))}
      </ul>

      {preview.lines.length === 0 ? (
        <p className="text-sm">{t('billImport.empty')}</p>
      ) : (
        <ul className="divide-y">
          {preview.lines.map(({ line, status, isForeign }, index) => (
            <li
              // The same purchase can repeat on a bill, so the position tells the lines apart
              key={`${index}-${line.date}`}
              className="flex justify-between gap-3 py-2 text-sm"
            >
              <span className="min-w-0">
                <span className="block truncate font-medium">
                  {line.description}
                  {line.installmentNumber &&
                    ` (${line.installmentNumber}/${line.installmentCount})`}
                </span>
                <span className="text-muted-foreground text-xs">
                  {formatDate(line.date)}
                  {isForeign && ` · ${t('billImport.foreign')}`}
                  {' · '}
                  <span
                    className={`rounded px-1.5 py-0.5 ${statusStyle[status]}`}
                  >
                    {t(`billImport.status.${status}`)}
                  </span>
                </span>
              </span>
              <span
                className={`whitespace-nowrap tabular-nums ${line.amount > 0 ? 'text-income' : ''}`}
              >
                {line.amount > 0 && '+'}
                {formatMoney(Math.abs(line.amount), currency)}
              </span>
            </li>
          ))}
        </ul>
      )}

      {error != null && (
        <p role="alert" className="text-destructive text-sm">
          {t(errorKey(error))}
        </p>
      )}
      <div className="grid gap-2 sm:grid-cols-2">
        <Button variant="outline" size="lg" onClick={onBack}>
          {t('billImport.back')}
        </Button>
        <Button
          size="lg"
          disabled={isPending || toSave.length === 0}
          onClick={onConfirm}
        >
          {isPending
            ? t('billImport.saving')
            : toSave.length === 0
              ? t('billImport.nothing')
              : t('billImport.confirm', { count: toSave.length })}
        </Button>
      </div>
    </div>
  )
}

function Result({
  result,
  onClose,
}: {
  result: Schemas['BillImportResultResponse']
  onClose: () => void
}) {
  const { t } = useTranslation()
  return (
    <div className="grid gap-4">
      <p role="status" className="text-sm">
        {t('billImport.done', result)}
      </p>
      <Button size="lg" onClick={onClose}>
        {t('billImport.close')}
      </Button>
    </div>
  )
}
