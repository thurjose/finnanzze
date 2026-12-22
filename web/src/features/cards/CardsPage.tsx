import { FileUp, Settings } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { errorKey, type Schemas } from '@/api/client'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { formatDate, formatMoney } from '@/lib/format'
import { BillImportPanel } from './BillImportPanel'
import { BillPanel } from './BillPanel'
import { CardSettingsPanel } from './CardSettingsPanel'
import { InstallmentProgress } from './InstallmentProgress'
import { useBills, useCards, useInstallmentPurchases } from './queries'

type Card = Schemas['CreditCardResponse']

export function CardsPage() {
  const { t } = useTranslation()
  const cards = useCards()

  return (
    <>
      <h1 className="mb-4 text-2xl">{t('cards.title')}</h1>
      {cards.isError ? (
        <p role="alert" className="text-destructive">
          {t(errorKey(cards.error))}
        </p>
      ) : cards.isPending ? (
        <div role="status" aria-label={t('common.loading')}>
          <Skeleton className="h-72" />
        </div>
      ) : cards.data.length === 0 ? (
        <div className="grid justify-items-center gap-4 py-12 text-center">
          <p className="text-muted-foreground">{t('cards.empty')}</p>
          <Button asChild>
            <Link to="/accounts">{t('accounts.new')}</Link>
          </Button>
        </div>
      ) : (
        <div className="grid gap-4">
          {cards.data.map((card) => (
            <CardSection key={card.accountId} card={card} />
          ))}
        </div>
      )}
    </>
  )
}

function CardSection({ card }: { card: Card }) {
  const { t } = useTranslation()
  const [isEditing, setIsEditing] = useState(false)
  const isConfigured = card.limit !== null

  return (
    <section className="bg-card rounded-xl border p-4">
      <div className="mb-3 flex items-center justify-between gap-2">
        <h2 className="text-lg">{card.name}</h2>
        {isConfigured && (
          <Button
            variant="ghost"
            size="icon"
            aria-label={t('cards.settings')}
            onClick={() => setIsEditing(true)}
          >
            <Settings />
          </Button>
        )}
      </div>
      {card.limit === null ? (
        <div className="grid justify-items-start gap-3">
          <p className="text-muted-foreground text-sm">
            {t('cards.notConfigured')}
          </p>
          <Button onClick={() => setIsEditing(true)}>
            {t('cards.configure')}
          </Button>
        </div>
      ) : (
        <CardDetails card={card} limit={card.limit} />
      )}
      {isEditing && (
        <CardSettingsPanel card={card} onClose={() => setIsEditing(false)} />
      )}
    </section>
  )
}

function CardDetails({ card, limit }: { card: Card; limit: number }) {
  const { t, i18n } = useTranslation()
  const bills = useBills(card.accountId)
  const purchases = useInstallmentPurchases()
  const [openBillId, setOpenBillId] = useState<string | null>(null)
  const [isImporting, setIsImporting] = useState(false)

  if (bills.isError || purchases.isError) {
    return (
      <p role="alert" className="text-destructive">
        {t(errorKey(bills.error ?? purchases.error))}
      </p>
    )
  }

  if (bills.isPending || purchases.isPending) {
    return <Skeleton className="h-48" />
  }

  const money = (amount: number) => formatMoney(amount, card.currencyCode)
  const current = bills.data.find(({ status }) => status === 'open')
  const currentIndex = current ? bills.data.indexOf(current) : bills.data.length
  // The last closed bill, which is the one to pay, the open one and the next
  // ones that already have something, such as installments
  const shown = bills.data
    .slice(Math.max(0, currentIndex - 1), currentIndex + 5)
    .filter(({ status, total }) => status !== 'future' || total > 0)
  const highest = Math.max(1, ...shown.map(({ total }) => total))
  const ongoing = purchases.data.filter(
    ({ accountId }) => accountId === card.accountId,
  )
  const openBill = bills.data.find(({ id }) => id === openBillId)

  return (
    <div className="grid gap-5">
      <div>
        <p className="text-muted-foreground text-sm">
          {t('cards.status.open')}
        </p>
        <p className="font-display text-3xl font-bold tabular-nums">
          {money(current?.total ?? 0)}
        </p>
        {current && (
          <p className="text-muted-foreground text-sm">
            {t('cards.dates', {
              closing: formatDate(current.closingDate),
              due: formatDate(current.dueDate),
            })}
          </p>
        )}
      </div>

      <div>
        <div className="bg-muted h-2 overflow-hidden rounded-full">
          <div
            className="bg-primary h-full"
            style={{
              width: `${Math.min(100, (card.usedLimit / limit) * 100)}%`,
            }}
          />
        </div>
        <p className="text-muted-foreground mt-1.5 text-xs">
          {t('cards.limitUsed', {
            used: money(card.usedLimit),
            limit: money(limit),
          })}
        </p>
      </div>

      {shown.length > 0 && (
        <ul className="grid auto-cols-fr grid-flow-col gap-2">
          {shown.map((bill) => (
            <li key={bill.id}>
              <button
                type="button"
                className="focus-visible:ring-ring grid w-full justify-items-center gap-1 rounded-lg p-1 text-xs outline-none focus-visible:ring-2"
                onClick={() => setOpenBillId(bill.id)}
              >
                <span className="flex h-16 w-full max-w-12 items-end">
                  <span
                    className={`w-full rounded-t-md rounded-b-sm ${bill.status === 'future' ? 'bg-primary/35' : 'bg-primary'}`}
                    style={{
                      height: `${Math.max(6, (bill.total / highest) * 100)}%`,
                    }}
                  />
                </span>
                <span className="font-medium tabular-nums">
                  {Math.round(bill.total)}
                </span>
                <span className="text-muted-foreground">
                  {shortMonth(bill.dueDate, i18n.language)}
                </span>
                <span
                  className={
                    bill.status === 'closed'
                      ? 'text-warning font-medium'
                      : 'text-muted-foreground'
                  }
                >
                  {t(`cards.shortStatus.${bill.status}`)}
                </span>
              </button>
            </li>
          ))}
        </ul>
      )}

      {ongoing.length > 0 && (
        <div className="grid gap-4 border-t pt-4">
          <h3 className="text-sm font-semibold">{t('cards.ongoing')}</h3>
          {ongoing.map((purchase) => (
            <InstallmentProgress
              key={purchase.id}
              purchase={purchase}
              currency={card.currencyCode}
            />
          ))}
        </div>
      )}

      {/* The due date of the PDF says which bill it is, so the import starts from the card (D-116) */}
      <Button
        variant="outline"
        className="justify-self-start"
        onClick={() => setIsImporting(true)}
      >
        <FileUp />
        {t('billImport.open')}
      </Button>

      {openBill && (
        <BillPanel
          bill={openBill}
          currency={card.currencyCode}
          onClose={() => setOpenBillId(null)}
        />
      )}
      {isImporting && (
        <BillImportPanel
          accountId={card.accountId}
          currency={card.currencyCode}
          onClose={() => setIsImporting(false)}
        />
      )}
    </div>
  )
}

function shortMonth(date: string, language: string): string {
  return new Intl.DateTimeFormat(language, { month: 'short', timeZone: 'UTC' })
    .format(new Date(date))
    .replace('.', '')
}
