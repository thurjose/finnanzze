// Values and dates stay in the Brazilian format in every language (D-027)
const numberFormat = new Intl.NumberFormat('pt-BR', {
  style: 'currency',
  currency: 'BRL',
})

export function formatMoney(amount: number, currency = 'BRL'): string {
  return currency === 'BRL'
    ? numberFormat.format(amount)
    : new Intl.NumberFormat('pt-BR', { style: 'currency', currency }).format(
        amount,
      )
}

/** Formats a "2026-12-02" without creating a Date, which could change the day with the time zone. */
export function formatDate(date: string): string {
  return date.split('-').reverse().join('/')
}

export interface Month {
  year: number
  month: number
}

export function addMonths({ year, month }: Month, amount: number): Month {
  const index = year * 12 + (month - 1) + amount
  return { year: Math.floor(index / 12), month: (index % 12) + 1 }
}

export function monthRange({ year, month }: Month): {
  from: string
  to: string
} {
  const prefix = `${year}-${String(month).padStart(2, '0')}`
  const lastDay = new Date(Date.UTC(year, month, 0)).getUTCDate()
  return { from: `${prefix}-01`, to: `${prefix}-${lastDay}` }
}

export function monthName({ year, month }: Month, language: string): string {
  const name = new Intl.DateTimeFormat(language, {
    month: 'long',
    timeZone: 'UTC',
  }).format(new Date(Date.UTC(year, month - 1, 1)))
  return `${name.charAt(0).toUpperCase()}${name.slice(1)} ${year}`
}

/** Today in São Paulo as "2026-12-02", whatever the time zone of the device. */
export function currentDate(): string {
  return new Intl.DateTimeFormat('en-CA', {
    timeZone: 'America/Sao_Paulo',
  }).format(new Date())
}

export function currentMonth(): Month {
  const [year, month] = currentDate().split('-')
  return { year: Number(year), month: Number(month) }
}
