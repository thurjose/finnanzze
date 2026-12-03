import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { api, read } from '@/api/client'
import { Button } from '@/components/ui/button'
import { text } from '@/lib/form'
import { AuthForm, Checkbox, Field } from './AuthLayout'
import { useSessionChange } from './session'

export function LoginPage() {
  const { t } = useTranslation()
  const onSessionChange = useSessionChange()
  const [codeStep, setCodeStep] = useState<{ keepSignedIn: boolean } | null>(
    null,
  )
  const login = useMutation({
    mutationFn: (data: FormData) =>
      read(
        api.POST('/api/auth/login', {
          body: {
            email: text(data, 'email'),
            password: text(data, 'password'),
            keepSignedIn: data.has('keepSignedIn'),
          },
        }),
      ),
    onSuccess: async ({ status }, data) => {
      if (status === 'twoFactorRequired') {
        setCodeStep({ keepSignedIn: data.has('keepSignedIn') })
      } else {
        await onSessionChange()
      }
    },
  })

  if (codeStep) {
    return <CodeStep keepSignedIn={codeStep.keepSignedIn} />
  }

  return (
    <AuthForm
      title={t('login.title')}
      submitLabel={t('login.submit')}
      isPending={login.isPending}
      error={login.error}
      onSubmit={login.mutate}
    >
      <Field
        name="email"
        type="email"
        label={t('auth.email')}
        autoComplete="username"
        autoFocus
      />
      <Field
        name="password"
        type="password"
        label={t('auth.password')}
        autoComplete="current-password"
      />
      <Checkbox
        name="keepSignedIn"
        label={t('login.keepSignedIn')}
        hint={t('login.keepSignedInHint')}
      />
    </AuthForm>
  )
}

function CodeStep({ keepSignedIn }: { keepSignedIn: boolean }) {
  const { t } = useTranslation()
  const onSuccess = useSessionChange()
  const [useRecoveryCode, setUseRecoveryCode] = useState(false)
  const confirm = useMutation({
    mutationFn: async (data: FormData) => {
      if (useRecoveryCode) {
        await api.POST('/api/auth/login/recovery-code', {
          body: { recoveryCode: text(data, 'recoveryCode') },
        })
      } else {
        await api.POST('/api/auth/login/two-factor', {
          body: {
            code: text(data, 'code'),
            keepSignedIn,
            rememberDevice: data.has('rememberDevice'),
          },
        })
      }
    },
    onSuccess,
  })

  return (
    <AuthForm
      title={t('login.codeTitle')}
      hint={useRecoveryCode ? undefined : t('login.codeHint')}
      submitLabel={t('login.submit')}
      isPending={confirm.isPending}
      error={confirm.error}
      onSubmit={confirm.mutate}
      footer={
        <Button
          type="button"
          variant="link"
          onClick={() => {
            confirm.reset()
            setUseRecoveryCode(!useRecoveryCode)
          }}
        >
          {t(
            useRecoveryCode
              ? 'login.useAuthenticator'
              : 'login.useRecoveryCode',
          )}
        </Button>
      }
    >
      {useRecoveryCode ? (
        <Field
          key="recovery"
          name="recoveryCode"
          label={t('login.recoveryCode')}
          autoComplete="off"
          autoFocus
        />
      ) : (
        <>
          <Field
            key="code"
            name="code"
            label={t('login.code')}
            inputMode="numeric"
            autoComplete="one-time-code"
            autoFocus
          />
          <Checkbox name="rememberDevice" label={t('login.rememberDevice')} />
        </>
      )}
    </AuthForm>
  )
}
