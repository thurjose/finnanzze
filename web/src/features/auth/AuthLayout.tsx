import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { errorKey } from '@/api/client'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'

interface AuthFormProps {
  title: string
  hint?: string
  submitLabel: string
  isPending: boolean
  error: unknown
  onSubmit: (data: FormData) => void
  children: ReactNode
  footer?: ReactNode
}

/** The page around the cards of the setup, the sign-in and the password. */
function AuthPage({ children }: { children: ReactNode }) {
  return (
    <main className="grid min-h-dvh place-items-center p-4">
      <div className="w-full max-w-sm">
        <p className="font-display mb-6 flex items-center gap-2 text-2xl font-bold tracking-tight">
          <img src="/favicon.svg" alt="" className="size-8" />
          Finnanzze
        </p>
        {children}
      </div>
    </main>
  )
}

/** A card with only a message, for the end of a flow. */
export function AuthMessage({
  title,
  text,
  children,
}: {
  title: string
  text: string
  children: ReactNode
}) {
  return (
    <AuthPage>
      <div className="bg-card grid gap-4 rounded-xl border p-6">
        <h1 className="text-xl">{title}</h1>
        <p role="status" className="text-sm">
          {text}
        </p>
        {children}
      </div>
    </AuthPage>
  )
}

/** The card shared by the setup, sign-in and code pages. */
export function AuthForm(props: AuthFormProps) {
  const { t } = useTranslation()

  return (
    <AuthPage>
      <form
        className="bg-card grid gap-4 rounded-xl border p-6"
        onSubmit={(event) => {
          event.preventDefault()
          props.onSubmit(new FormData(event.currentTarget))
        }}
      >
        <h1 className="text-xl">{props.title}</h1>
        {props.hint && (
          <p className="text-muted-foreground text-sm">{props.hint}</p>
        )}
        {props.children}
        {props.error != null && (
          <p role="alert" className="text-destructive text-sm">
            {t(errorKey(props.error))}
          </p>
        )}
        <Button type="submit" size="lg" disabled={props.isPending}>
          {props.submitLabel}
        </Button>
        {props.footer}
      </form>
    </AuthPage>
  )
}

export function Field({
  label,
  hint,
  ...input
}: React.ComponentProps<'input'> & {
  name: string
  label: string
  hint?: string
}) {
  return (
    <div className="grid gap-2">
      <Label htmlFor={input.name}>{label}</Label>
      <Input
        id={input.name}
        required
        className="h-11"
        aria-describedby={hint && `${input.name}-hint`}
        {...input}
      />
      {hint && (
        <p id={`${input.name}-hint`} className="text-muted-foreground text-sm">
          {hint}
        </p>
      )}
    </div>
  )
}

export function Checkbox({
  label,
  hint,
  ...input
}: React.ComponentProps<'input'> & { label: string; hint?: string }) {
  return (
    <label className="flex items-start gap-3 text-sm">
      <input
        type="checkbox"
        className="accent-primary mt-0.5 size-4 shrink-0"
        {...input}
      />
      <span>
        {label}
        {hint && <span className="text-muted-foreground block">{hint}</span>}
      </span>
    </label>
  )
}
