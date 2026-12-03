import { useTranslation } from 'react-i18next'

interface KindPickerProps {
  isIncome: boolean
  onChange: (isIncome: boolean) => void
}

export function KindPicker({ isIncome, onChange }: KindPickerProps) {
  const { t } = useTranslation()

  return (
    <div
      role="radiogroup"
      aria-label={t('quick.kind')}
      className="bg-muted grid grid-cols-2 gap-1 rounded-lg p-1"
    >
      {[false, true].map((income) => (
        <label
          key={String(income)}
          className="has-checked:bg-card has-focus-visible:ring-ring rounded-md py-2 text-center text-sm font-medium has-checked:shadow-sm has-focus-visible:ring-2"
        >
          <input
            type="radio"
            name="kind"
            className="sr-only"
            checked={isIncome === income}
            onChange={() => onChange(income)}
          />
          {t(income ? 'quick.income' : 'quick.expense')}
        </label>
      ))}
    </div>
  )
}
