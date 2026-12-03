import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { Schemas } from '@/api/client'
import { EditPanel } from '@/components/EditPanel'
import { MoneyInput } from '@/components/MoneyInput'
import { Label } from '@/components/ui/label'
import { NativeSelect, NativeSelectOption } from '@/components/ui/native-select'
import { useSaveCard } from './queries'

const days = Array.from({ length: 31 }, (_, index) => index + 1)

interface CardSettingsPanelProps {
  card: Schemas['CreditCardResponse']
  onClose: () => void
}

export function CardSettingsPanel({ card, onClose }: CardSettingsPanelProps) {
  const { t } = useTranslation()
  const save = useSaveCard(card.accountId)
  const [cents, setCents] = useState(Math.round((card.limit ?? 0) * 100))
  const [closingDay, setClosingDay] = useState(card.closingDay ?? 25)
  const [dueDay, setDueDay] = useState(card.dueDay ?? 5)

  return (
    <EditPanel
      title={t('cards.settings')}
      onClose={onClose}
      onSave={() =>
        save.mutate(
          { limit: cents / 100, closingDay, dueDay },
          { onSuccess: onClose },
        )
      }
      isPending={save.isPending}
      error={save.error}
    >
      <div className="grid gap-2">
        <Label htmlFor="limit">{t('cards.limit')}</Label>
        <MoneyInput
          id="limit"
          data-autofocus
          className="border-input focus-visible:ring-ring h-9 rounded-md border bg-transparent px-3 tabular-nums outline-none focus-visible:ring-2"
          cents={cents}
          onCentsChange={setCents}
          currency={card.currencyCode}
        />
      </div>
      <div className="grid grid-cols-2 gap-4">
        <DayField
          id="closing-day"
          label={t('cards.closingDay')}
          value={closingDay}
          onChange={setClosingDay}
        />
        <DayField
          id="due-day"
          label={t('cards.dueDay')}
          value={dueDay}
          onChange={setDueDay}
        />
      </div>
      <p className="text-muted-foreground text-sm">{t('cards.closingHint')}</p>
    </EditPanel>
  )
}

interface DayFieldProps {
  id: string
  label: string
  value: number
  onChange: (day: number) => void
}

function DayField({ id, label, value, onChange }: DayFieldProps) {
  return (
    <div className="grid gap-2">
      <Label htmlFor={id}>{label}</Label>
      <NativeSelect
        id={id}
        className="w-full"
        value={value}
        onChange={(event) => onChange(Number(event.target.value))}
      >
        {days.map((day) => (
          <NativeSelectOption key={day}>{day}</NativeSelectOption>
        ))}
      </NativeSelect>
    </div>
  )
}
