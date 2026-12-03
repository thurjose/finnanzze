import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { i18n } from '@/i18n'
import { mockApi, renderWithApi } from '@/test/api'
import { SecuritySection } from './SecuritySection'

const session = (twoFactorEnabled: boolean) => ({
  needsSetup: false,
  isSignedIn: true,
  email: 'owner@finnanzze.example',
  twoFactorEnabled,
})

beforeEach(() => i18n.changeLanguage('pt'))
afterEach(() => vi.unstubAllGlobals())

test('turns the two-step on and only closes the codes when the user confirms', async () => {
  const sent = mockApi({
    '/api/auth/session': [200, session(false)],
    '/api/auth/two-factor/start': [
      200,
      { sharedKey: 'ABCD', authenticatorUri: 'otpauth://x' },
    ],
    '/api/auth/two-factor/enable': [
      200,
      { recoveryCodes: ['AAAAA-11111', 'BBBBB-22222'] },
    ],
  })
  renderWithApi(<SecuritySection />)

  await userEvent.click(
    await screen.findByRole('button', { name: 'Ativar duas etapas' }),
  )
  expect(await screen.findByText('ABCD')).toBeInTheDocument()
  await userEvent.type(screen.getByLabelText('Código'), '123456{Enter}')

  expect(await screen.findByText('AAAAA-11111')).toBeInTheDocument()
  expect(
    screen.queryByRole('button', { name: 'Fechar' }),
  ).not.toBeInTheDocument()
  expect(sent.at(-1)).toEqual({
    path: '/api/auth/two-factor/enable',
    body: { code: '123456' },
  })

  await userEvent.click(screen.getByRole('button', { name: 'Já guardei' }))
  expect(screen.queryByText('AAAAA-11111')).not.toBeInTheDocument()
})

test('keeps the form open when the current password is wrong', async () => {
  mockApi({
    '/api/auth/session': [200, session(false)],
    '/api/auth/password': [400, { code: 'auth.wrong_password' }],
  })
  renderWithApi(<SecuritySection />)

  await userEvent.click(
    await screen.findByRole('button', { name: 'Trocar senha' }),
  )
  await userEvent.type(screen.getByLabelText('Senha atual'), 'wrong')
  await userEvent.type(
    screen.getByLabelText('Nova senha'),
    'another long password{Enter}',
  )

  expect(await screen.findByRole('alert')).toHaveTextContent('Senha incorreta.')
})

test('asks for the password to turn the two-step off', async () => {
  const sent = mockApi({
    '/api/auth/session': [200, session(true)],
    '/api/auth/two-factor/disable': [200, {}],
  })
  renderWithApi(<SecuritySection />)

  await userEvent.click(
    await screen.findByRole('button', { name: 'Desativar duas etapas' }),
  )
  await userEvent.type(
    screen.getByLabelText('Senha'),
    'correct horse battery{Enter}',
  )

  await waitFor(() =>
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument(),
  )
  expect(sent).toEqual([
    {
      path: '/api/auth/two-factor/disable',
      body: { password: 'correct horse battery' },
    },
  ])
})
