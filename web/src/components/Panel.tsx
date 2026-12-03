import { X } from 'lucide-react'
import { useEffect, useRef, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Button } from './ui/button'

interface PanelProps {
  title: string
  /** Without it, the panel only closes when its content decides, for something that cannot be lost. */
  onClose?: () => void
  children: ReactNode
}

/** Opens from the bottom on the phone and in the center on larger screens. Mount it to open, unmount it to close. */
export function Panel({ title, onClose, children }: PanelProps) {
  const { t } = useTranslation()
  const dialog = useRef<HTMLDialogElement>(null)

  // The native dialog already traps the focus, closes with Esc and returns the focus to the button
  useEffect(() => {
    const element = dialog.current
    element?.showModal()
    // Opening focuses the close button, and React does not write the autofocus attribute that would change it
    element?.querySelector<HTMLElement>('[data-autofocus]')?.focus()
    return () => element?.close()
  }, [])

  return (
    <dialog
      ref={dialog}
      aria-labelledby="panel-title"
      onCancel={(event) => {
        event.preventDefault()
        onClose?.()
      }}
      onClose={(event) => {
        // Browsers close it by force on the second Esc, without asking
        const element = event.currentTarget
        if (element.isConnected && !element.open) {
          if (onClose) {
            onClose()
          } else {
            element.showModal()
          }
        }
      }}
      onClick={(event) => {
        if (event.target === event.currentTarget) {
          onClose?.()
        }
      }}
      className="bg-card text-card-foreground m-auto mb-0 max-h-[92dvh] w-full max-w-full overflow-y-auto rounded-t-2xl border p-0 transition-transform duration-200 backdrop:bg-black/50 sm:mb-auto sm:max-w-md sm:rounded-2xl starting:translate-y-8"
    >
      <div className="p-5 pb-[max(1.25rem,env(safe-area-inset-bottom))]">
        <div className="mb-4 flex items-center justify-between">
          <h2 id="panel-title" className="text-lg">
            {title}
          </h2>
          {onClose && (
            <Button
              variant="ghost"
              size="icon"
              aria-label={t('common.close')}
              onClick={onClose}
            >
              <X />
            </Button>
          )}
        </div>
        {children}
      </div>
    </dialog>
  )
}
