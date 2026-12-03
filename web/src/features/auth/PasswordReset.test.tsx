import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { i18n } from '@/i18n'
import { mockApi, renderWithApi } from '@/test/api'
import { LoginPage } from './LoginPage'
import { ResetPasswordPage } from './ResetPasswordPage'

const session = (canResetByEmail: boolean) => ({
  needsSetup: false,
  isSignedIn: false,
  email: null,
  twoFactorEnabled: false,
  canResetByEmail,
})

beforeEach(() => i18n.changeLanguage('pt'))
afterEach(() => vi.unstubAllGlobals())

test('offers the link only when the server sends email', async () => {
  mockApi({ '/api/auth/session': [200, session(false)] })
  renderWithApi(<LoginPage />)

  await screen.findByRole('heading', { name: 'Entrar' })
  await waitFor(() =>
    expect(
      screen.queryByRole('button', { name: 'Esqueci minha senha' }),
    ).not.toBeInTheDocument(),
  )
})

test('asks for the email and gives the same answer for any of them', async () => {
  const sent = mockApi({
    '/api/auth/session': [200, session(true)],
    'POST /api/auth/forgot-password': [204, null],
  })
  renderWithApi(<LoginPage />)

  await userEvent.click(
    await screen.findByRole('button', { name: 'Esqueci minha senha' }),
  )
  await userEvent.type(screen.getByLabelText('E-mail'), 'eu@exemplo.com')
  await userEvent.click(screen.getByRole('button', { name: 'Enviar link' }))

  expect(await screen.findByRole('status')).toHaveTextContent(
    'Se o e-mail for o da conta, o link chega em instantes.',
  )
  expect(sent).toEqual([
    {
      path: '/api/auth/forgot-password',
      body: { email: 'eu@exemplo.com' },
    },
  ])
})

test('sends the user and the token of the link with the new password', async () => {
  const sent = mockApi({
    'POST /api/auth/reset-password': [204, null],
    '/api/auth/session': [200, session(true)],
  })
  renderWithApi(<ResetPasswordPage />, '/reset-password?user=u1&token=abc')

  await userEvent.type(
    screen.getByLabelText('Nova senha'),
    'uma senha nova e longa',
  )
  await userEvent.click(screen.getByRole('button', { name: 'Salvar senha' }))

  expect(
    await screen.findByText('Senha alterada. Entre com a senha nova.'),
  ).toBeInTheDocument()
  expect(sent).toEqual([
    {
      path: '/api/auth/reset-password',
      body: {
        userId: 'u1',
        token: 'abc',
        newPassword: 'uma senha nova e longa',
      },
    },
  ])
})

test('explains when the link expired or was used', async () => {
  mockApi({
    'POST /api/auth/reset-password': [400, { code: 'auth.invalid_reset_link' }],
  })
  renderWithApi(<ResetPasswordPage />, '/reset-password?user=u1&token=old')

  await userEvent.type(
    screen.getByLabelText('Nova senha'),
    'uma senha nova e longa',
  )
  await userEvent.click(screen.getByRole('button', { name: 'Salvar senha' }))

  expect(await screen.findByRole('alert')).toHaveTextContent(
    'Este link venceu ou já foi usado.',
  )
})
