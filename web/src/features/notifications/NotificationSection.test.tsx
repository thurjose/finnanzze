import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { i18n } from '@/i18n'
import { mockApi, renderWithApi } from '@/test/api'
import { NotificationSection } from './NotificationSection'

const topic = (name: string) => ({
  topic: name,
  isEnabled: true,
  push: true,
  email: true,
})
const settings = {
  pushAvailable: true,
  emailAvailable: true,
  pushPublicKey: 'key',
  topics: ['sync', 'authorization', 'bills', 'newDevice'].map(topic),
}
const responses: Parameters<typeof mockApi>[0] = {
  '/api/notifications/settings': [200, settings],
  'PUT /api/notifications/settings/bills': [
    200,
    { ...topic('bills'), isEnabled: false },
  ],
  'POST /api/notifications/test': [200, { devices: 2, email: true }],
}

beforeEach(() => i18n.changeLanguage('pt'))
afterEach(() => vi.unstubAllGlobals())

test('asks before turning off an important notice', async () => {
  const sent = mockApi(responses)
  renderWithApi(<NotificationSection />)

  await userEvent.click(await screen.findByRole('switch', { name: 'Faturas' }))
  const dialog = screen.getByRole('dialog', { name: 'Desligar este aviso?' })
  expect(sent).toHaveLength(0)
  await userEvent.click(
    within(dialog).getByRole('button', { name: 'Desligar' }),
  )

  await waitFor(() =>
    expect(sent).toEqual([
      {
        path: '/api/notifications/settings/bills',
        body: { isEnabled: false, push: true, email: true },
      },
    ]),
  )
  expect(
    await screen.findByRole('switch', { name: 'Faturas' }),
  ).not.toBeChecked()
})

test('keeps the notice on when the question is cancelled', async () => {
  const sent = mockApi(responses)
  renderWithApi(<NotificationSection />)

  await userEvent.click(await screen.findByRole('switch', { name: 'Faturas' }))
  await userEvent.click(screen.getByRole('button', { name: 'Manter ligado' }))

  expect(sent).toHaveLength(0)
  expect(screen.getByRole('switch', { name: 'Faturas' })).toBeChecked()
})

test('disables the channels the server cannot use, and says why', async () => {
  mockApi({
    ...responses,
    '/api/notifications/settings': [
      200,
      { ...settings, emailAvailable: false, pushPublicKey: null },
    ],
  })
  renderWithApi(<NotificationSection />)

  const bills = await screen.findByRole('group', { name: 'Faturas' })
  expect(within(bills).getByRole('checkbox', { name: 'E-mail' })).toBeDisabled()
  expect(
    within(bills).getByRole('checkbox', { name: 'Notificação' }),
  ).toBeEnabled()
  expect(
    screen.getByText(/O e-mail está desligado no servidor/),
  ).toBeInTheDocument()
})

test('sends a test and says how many devices got it', async () => {
  mockApi(responses)
  renderWithApi(<NotificationSection />)

  await userEvent.click(
    await screen.findByRole('button', { name: 'Enviar um teste' }),
  )

  expect(
    await screen.findByText(
      'Teste enviado para 2 dispositivos. O e-mail também foi enviado.',
    ),
  ).toBeInTheDocument()
})
