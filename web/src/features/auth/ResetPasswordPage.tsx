import { useMutation } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { useNavigate, useSearchParams } from 'react-router'
import { api } from '@/api/client'
import { Button } from '@/components/ui/button'
import { text } from '@/lib/form'
import { AuthForm, AuthMessage, Field } from './AuthLayout'
import { useSessionChange } from './session'

/** Opened from the link in the email, with the user and the token in the address. */
export function ResetPasswordPage() {
  const { t } = useTranslation()
  const [params] = useSearchParams()
  const navigate = useNavigate()
  const onSessionChange = useSessionChange()
  const reset = useMutation({
    mutationFn: (data: FormData) =>
      api.POST('/api/auth/reset-password', {
        body: {
          userId: params.get('user') ?? '',
          token: params.get('token') ?? '',
          newPassword: text(data, 'newPassword'),
        },
      }),
    // The new password ends every session, this one included
    onSuccess: onSessionChange,
  })

  if (reset.isSuccess) {
    return (
      <AuthMessage title={t('reset.title')} text={t('reset.done')}>
        <Button size="lg" onClick={() => void navigate('/', { replace: true })}>
          {t('reset.signIn')}
        </Button>
      </AuthMessage>
    )
  }

  return (
    <AuthForm
      title={t('reset.title')}
      hint={t('reset.hint')}
      submitLabel={t('reset.submit')}
      isPending={reset.isPending}
      error={reset.error}
      onSubmit={reset.mutate}
    >
      <Field
        name="newPassword"
        type="password"
        label={t('security.newPassword')}
        autoComplete="new-password"
        minLength={12}
        autoFocus
      />
    </AuthForm>
  )
}
