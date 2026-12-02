import type { ComponentProps } from 'react'
import { formatMoney } from '@/lib/format'

const maxDigits = 13

interface MoneyInputProps extends Omit<
  ComponentProps<'input'>,
  'value' | 'onChange'
> {
  /** Whole cents, so the amount never goes through a fraction while it is typed. */
  cents: number
  onCentsChange: (cents: number) => void
  currency?: string
}

/** The digits enter from the right, as in bank apps: 4890 becomes 48,90. */
export function MoneyInput({
  cents,
  onCentsChange,
  currency,
  ...input
}: MoneyInputProps) {
  return (
    <input
      inputMode="numeric"
      autoComplete="off"
      {...input}
      value={formatMoney(cents / 100, currency)}
      onChange={(event) =>
        onCentsChange(
          Number(event.target.value.replace(/\D/g, '').slice(0, maxDigits)),
        )
      }
    />
  )
}
