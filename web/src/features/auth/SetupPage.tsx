import { useMutation } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { api } from '@/api/client'
import { text } from '@/lib/form'
import { AuthForm, Field } from './AuthLayout'
import { useSessionChange } from './session'

export function SetupPage() {
  const { t, i18n } = useTranslation()
  const onSuccess = useSessionChange()
  const setup = useMutation({
    mutationFn: (data: FormData) =>
      api.POST('/api/auth/setup', {
        body: {
          setupCode: text(data, 'setupCode'),
          email: text(data, 'email'),
          password: text(data, 'password'),
          language: i18n.language,
        },
      }),
    onSuccess,
  })

  return (
    <AuthForm
      title={t('setup.title')}
      hint={t('setup.hint')}
      submitLabel={t('setup.submit')}
      isPending={setup.isPending}
      error={setup.error}
      onSubmit={setup.mutate}
    >
      <Field
        name="setupCode"
        label={t('setup.code')}
        autoComplete="off"
        autoFocus
      />
      <Field
        name="email"
        type="email"
        label={t('auth.email')}
        autoComplete="username"
      />
      <Field
        name="password"
        type="password"
        label={t('auth.password')}
        hint={t('setup.passwordHint')}
        minLength={12}
        autoComplete="new-password"
      />
    </AuthForm>
  )
}
