import { useTranslation } from 'react-i18next'
import type { Schemas } from '@/api/client'
import { InstallmentProgress } from '@/features/cards/InstallmentProgress'
import {
  useBills,
  useCards,
  useInstallmentPurchases,
} from '@/features/cards/queries'
import { formatDate, formatMoney } from '@/lib/format'
import { BillsChart } from './BillsChart'
import { HomeBlock } from './HomeBlock'

/** What the cards will charge: the open bill, the limit and the next bills with their installments. */
export function CardsOverview() {
  const { t } = useTranslation()
  const cards = useCards()
  const configured = cards.data?.filter(({ limit }) => limit !== null) ?? []

  // Without a card there is nothing to show, and the cards screen invites to add one
  if (cards.isSuccess && cards.data.length === 0) {
    return null
  }

  return (
    <HomeBlock
      title={t('home.cards')}
      link={{ to: '/cards', label: t('home.details') }}
      query={cards}
    >
      {configured.length === 0 ? (
        <p className="text-muted-foreground text-sm">
          {t('cards.notConfigured')}
        </p>
      ) : (
        <div className="grid gap-6 divide-y">
          {configured.map((card) => (
            <CardOverview key={card.accountId} card={card} />
          ))}
        </div>
      )}
    </HomeBlock>
  )
}

function CardOverview({ card }: { card: Schemas['CreditCardResponse'] }) {
  const { t } = useTranslation()
  const bills = useBills(card.accountId)
  const purchases = useInstallmentPurchases()
  const open = bills.data?.find(({ status }) => status === 'open')
  const limit = card.limit ?? 0
  const ongoing =
    purchases.data?.filter(({ accountId }) => accountId === card.accountId) ??
    []
  const money = (amount: number) => formatMoney(amount, card.currencyCode)

  return (
    <div className="grid gap-4 pb-6 last:pb-0">
      <div>
        <p className="text-sm font-medium">{card.name}</p>
        <p className="font-display text-2xl font-bold tabular-nums">
          {money(open?.total ?? 0)}
        </p>
        {open && (
          <p className="text-muted-foreground text-xs">
            {t('cards.dates', {
              closing: formatDate(open.closingDate),
              due: formatDate(open.dueDate),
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

      {bills.data && (
        <BillsChart bills={bills.data} currency={card.currencyCode} />
      )}

      {ongoing.length > 0 && (
        <div className="grid gap-4">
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
    </div>
  )
}
