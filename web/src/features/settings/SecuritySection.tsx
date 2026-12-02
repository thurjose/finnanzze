import { useMutation } from '@tanstack/react-query'
import { QRCodeSVG } from 'qrcode.react'
import { useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { api, errorKey, read, type Schemas } from '@/api/client'
import { Panel } from '@/components/Panel'
import { Button } from '@/components/ui/button'
import { Field } from '@/features/auth/AuthLayout'
import { useSession, useSessionChange } from '@/features/auth/session'
import { text } from '@/lib/form'

type OpenPanel =
  | { name: 'password' }
  | { name: 'enable'; setup: Schemas['TwoFactorSetupResponse'] }
  | { name: 'disable' }
  | { name: 'newCodes' }
  | { name: 'codes'; codes: string[] }

export function SecuritySection() {
  const { t } = useTranslation()
  const session = useSession()
  const onSessionChange = useSessionChange()
  const [panel, setPanel] = useState<OpenPanel | null>(null)
  const start = useMutation({
    mutationFn: () => read(api.POST('/api/auth/two-factor/start')),
    onSuccess: (setup) => setPanel({ name: 'enable', setup }),
  })
  const logoutEverywhere = useMutation({
    mutationFn: () => api.POST('/api/auth/logout-everywhere'),
    onSuccess: onSessionChange,
  })
  const error = start.error ?? logoutEverywhere.error

  function close() {
    setPanel(null)
    void session.refetch()
  }

  return (
    <section className="bg-card rounded-xl border p-4">
      <h2 className="mb-1 font-sans text-base font-semibold tracking-normal">
        {t('security.title')}
      </h2>
      <p className="text-muted-foreground mb-4 text-sm">
        {t(
          session.data?.twoFactorEnabled
            ? 'security.twoFactorOn'
            : 'security.twoFactorOff',
        )}
      </p>
      <div className="flex flex-wrap gap-2">
        {session.data?.twoFactorEnabled ? (
          <>
            <Button
              variant="outline"
              onClick={() => setPanel({ name: 'newCodes' })}
            >
              {t('security.newCodes')}
            </Button>
            <Button
              variant="outline"
              onClick={() => setPanel({ name: 'disable' })}
            >
              {t('security.disable')}
            </Button>
          </>
        ) : (
          <Button disabled={start.isPending} onClick={() => start.mutate()}>
            {t('security.enable')}
          </Button>
        )}
        <Button
          variant="outline"
          onClick={() => setPanel({ name: 'password' })}
        >
          {t('security.changePassword')}
        </Button>
        <Button
          variant="outline"
          disabled={logoutEverywhere.isPending}
          onClick={() => logoutEverywhere.mutate()}
        >
          {t('security.logoutEverywhere')}
        </Button>
      </div>
      {error && (
        <p role="alert" className="text-destructive mt-3 text-sm">
          {t(errorKey(error))}
        </p>
      )}

      {panel?.name === 'password' && (
        <FormPanel
          title={t('security.changePassword')}
          hint={t('security.changePasswordHint')}
          submitLabel={t('common.save')}
          onClose={close}
          action={async (data) => {
            await api.PUT('/api/auth/password', {
              body: {
                currentPassword: text(data, 'currentPassword'),
                newPassword: text(data, 'newPassword'),
              },
            })
            close()
          }}
        >
          <Field
            name="currentPassword"
            type="password"
            label={t('security.currentPassword')}
            autoComplete="current-password"
            data-autofocus
          />
          <Field
            name="newPassword"
            type="password"
            label={t('security.newPassword')}
            hint={t('setup.passwordHint')}
            minLength={12}
            autoComplete="new-password"
          />
        </FormPanel>
      )}

      {panel?.name === 'enable' && (
        <FormPanel
          title={t('security.enable')}
          hint={t('security.enableHint')}
          submitLabel={t('security.enable')}
          onClose={close}
          action={async (data) => {
            const { recoveryCodes } = await read(
              api.POST('/api/auth/two-factor/enable', {
                body: { code: text(data, 'code') },
              }),
            )
            setPanel({ name: 'codes', codes: recoveryCodes })
          }}
        >
          {/* Always dark on white, which is what cameras read best */}
          <div className="mx-auto rounded-xl bg-white p-3">
            <QRCodeSVG
              value={panel.setup.authenticatorUri}
              size={176}
              title={t('security.qrCode')}
            />
          </div>
          <p className="text-muted-foreground text-center text-sm">
            {t('security.manualKey')}
            <code className="text-foreground block break-all select-all">
              {panel.setup.sharedKey}
            </code>
          </p>
          <Field
            name="code"
            label={t('login.code')}
            inputMode="numeric"
            autoComplete="one-time-code"
            data-autofocus
          />
        </FormPanel>
      )}

      {panel?.name === 'disable' && (
        <FormPanel
          title={t('security.disable')}
          hint={t('security.disableHint')}
          submitLabel={t('security.disable')}
          onClose={close}
          action={async (data) => {
            await api.POST('/api/auth/two-factor/disable', {
              body: { password: text(data, 'password') },
            })
            close()
          }}
        >
          <PasswordField />
        </FormPanel>
      )}

      {panel?.name === 'newCodes' && (
        <FormPanel
          title={t('security.newCodes')}
          hint={t('security.newCodesHint')}
          submitLabel={t('security.newCodes')}
          onClose={close}
          action={async (data) => {
            const { recoveryCodes } = await read(
              api.POST('/api/auth/two-factor/recovery-codes', {
                body: { password: text(data, 'password') },
              }),
            )
            setPanel({ name: 'codes', codes: recoveryCodes })
          }}
        >
          <PasswordField />
        </FormPanel>
      )}

      {panel?.name === 'codes' && (
        <CodesPanel codes={panel.codes} onClose={close} />
      )}
    </section>
  )
}

interface FormPanelProps {
  title: string
  hint: string
  submitLabel: string
  onClose: () => void
  action: (data: FormData) => Promise<void>
  children: ReactNode
}

function FormPanel({
  title,
  hint,
  submitLabel,
  onClose,
  action,
  children,
}: FormPanelProps) {
  const { t } = useTranslation()
  const submit = useMutation({ mutationFn: action })

  return (
    <Panel title={title} onClose={onClose}>
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault()
          submit.mutate(new FormData(event.currentTarget))
        }}
      >
        <p className="text-muted-foreground text-sm">{hint}</p>
        {children}
        {submit.isError && (
          <p role="alert" className="text-destructive text-sm">
            {t(errorKey(submit.error))}
          </p>
        )}
        <Button type="submit" size="lg" disabled={submit.isPending}>
          {submitLabel}
        </Button>
      </form>
    </Panel>
  )
}

function PasswordField() {
  const { t } = useTranslation()
  return (
    <Field
      name="password"
      type="password"
      label={t('auth.password')}
      autoComplete="current-password"
      data-autofocus
    />
  )
}

/** The codes are shown only once, so this panel only closes with the button that confirms it. */
function CodesPanel({
  codes,
  onClose,
}: {
  codes: string[]
  onClose: () => void
}) {
  const { t } = useTranslation()
  const [isCopied, setIsCopied] = useState(false)

  return (
    <Panel title={t('security.codesTitle')}>
      <div className="grid gap-4">
        <p className="text-muted-foreground text-sm">
          {t('security.codesHint')}
        </p>
        <ul className="bg-muted grid grid-cols-2 gap-2 rounded-xl p-4 text-center font-mono text-sm select-all">
          {codes.map((code) => (
            <li key={code}>{code}</li>
          ))}
        </ul>
        <Button
          variant="outline"
          size="lg"
          onClick={() =>
            void navigator.clipboard
              .writeText(codes.join('\n'))
              .then(() => setIsCopied(true))
          }
        >
          {t(isCopied ? 'security.codesCopied' : 'security.codesCopy')}
        </Button>
        <Button size="lg" onClick={onClose}>
          {t('security.codesSaved')}
        </Button>
      </div>
    </Panel>
  )
}
