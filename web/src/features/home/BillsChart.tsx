import { useTranslation } from 'react-i18next'
import {
  Bar,
  BarChart,
  LabelList,
  Rectangle,
  XAxis,
  YAxis,
  type BarShapeProps,
} from 'recharts'
import type { Schemas } from '@/api/client'
import { formatMoney } from '@/lib/format'

/** The open bill and the next ones that installments already fill. */
const maxBills = 5

interface BillsChartProps {
  bills: Schemas['BillResponse'][]
  currency: string
}

export function BillsChart({ bills, currency }: BillsChartProps) {
  const { t, i18n } = useTranslation()
  const open = bills.findIndex(({ status }) => status === 'open')
  const data = bills
    .slice(Math.max(0, open))
    .filter(({ status, total }) => status === 'open' || total > 0)
    .slice(0, maxBills)
    .map((bill) => ({
      month: shortMonth(bill.dueDate, i18n.language),
      total: bill.total,
      isFuture: bill.status === 'future',
    }))

  if (data.length === 0) {
    return null
  }

  return (
    // The chart is a picture for screen readers, so the label says what it shows
    <div
      role="img"
      aria-label={t('home.billsChart', {
        bills: data
          .map(({ month, total }) => `${month} ${formatMoney(total, currency)}`)
          .join(', '),
      })}
    >
      <BarChart
        data={data}
        responsive
        accessibilityLayer={false}
        margin={{ top: 20, right: 0, bottom: 0, left: 0 }}
        style={{ width: '100%', height: 140 }}
      >
        <XAxis
          dataKey="month"
          axisLine={false}
          tickLine={false}
          tick={{ className: 'fill-muted-foreground text-xs' }}
        />
        <YAxis hide />
        <Bar dataKey="total" isAnimationActive={false} shape={BillBar}>
          <LabelList
            dataKey="total"
            position="top"
            className="fill-foreground text-xs font-medium"
            formatter={(value) => Math.round(Number(value))}
          />
        </Bar>
      </BarChart>
      <p className="text-muted-foreground flex gap-4 text-xs">
        <span className="flex items-center gap-1.5">
          <span className="bg-primary size-2.5 rounded-sm" />
          {t('cards.status.open')}
        </span>
        <span className="flex items-center gap-1.5">
          <span className="bg-primary/35 size-2.5 rounded-sm" />
          {t('home.projection')}
        </span>
      </p>
    </div>
  )
}

// The projected bills are lighter, as in the cards screen
function BillBar(props: BarShapeProps) {
  const { isFuture } = props.payload as { isFuture: boolean }
  return (
    <Rectangle
      {...props}
      radius={[6, 6, 2, 2]}
      className={isFuture ? 'fill-primary/35' : 'fill-primary'}
    />
  )
}

function shortMonth(date: string, language: string): string {
  return new Intl.DateTimeFormat(language, { month: 'short', timeZone: 'UTC' })
    .format(new Date(date))
    .replace('.', '')
}
