import { useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { errorKey } from '@/api/client'
import { Panel } from './Panel'
import { Button } from './ui/button'

interface EditPanelProps {
  title: string
  onClose: () => void
  onSave: () => void
  /** Only for something that already exists. */
  onDelete?: () => void
  deleteHint?: string
  isPending: boolean
  error: unknown
  children: ReactNode
}

/** A form in a panel, with the save button and a deletion in two steps. */
export function EditPanel(props: EditPanelProps) {
  const { t } = useTranslation()
  const [isConfirming, setIsConfirming] = useState(false)

  return (
    <Panel title={props.title} onClose={props.onClose}>
      <form
        className="grid gap-5"
        onSubmit={(event) => {
          event.preventDefault()
          props.onSave()
        }}
      >
        {props.children}
        {props.error != null && (
          <p role="alert" className="text-destructive text-sm">
            {t(errorKey(props.error))}
          </p>
        )}
        <Button type="submit" size="lg" disabled={props.isPending}>
          {t('common.save')}
        </Button>
        {props.onDelete && (
          <div className="grid gap-2">
            {isConfirming && props.deleteHint && (
              <p className="text-muted-foreground text-center text-sm">
                {props.deleteHint}
              </p>
            )}
            <Button
              type="button"
              variant="ghost"
              className="text-destructive hover:text-destructive"
              disabled={props.isPending}
              onClick={
                isConfirming ? props.onDelete : () => setIsConfirming(true)
              }
            >
              {t(isConfirming ? 'common.confirmDelete' : 'common.delete')}
            </Button>
          </div>
        )}
      </form>
    </Panel>
  )
}
