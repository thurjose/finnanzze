import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { i18n } from '@/i18n'
import { mockApi, renderWithApi } from '@/test/api'
import { NoticesButton } from './NoticesButton'

const notice = (id: string, type: string, isRead: boolean, extra = {}) => ({
  id,
  type,
  topic: 'bills',
  subject: 'Cartão Banco B',
  amount: 378.87,
  date: '2026-12-15',
  createdAt: '2026-12-12T12:00:00Z',
  isRead,
  ...extra,
})
const responses: Parameters<typeof mockApi>[0] = {
  '/api/notifications': [
    200,
    [
      notice('closing', 'billClosing', false),
      notice('device', 'newDevice', false, {
        topic: 'newDevice',
        subject: 'Safari · iPhone',
        amount: null,
        date: null,
      }),
      notice('due', 'billDue', true),
    ],
  ],
  'POST /api/notifications/closing/read': [204, null],
  'POST /api/notifications/read': [204, null],
}

beforeEach(() => i18n.changeLanguage('pt'))
afterEach(() => vi.unstubAllGlobals())

test('counts the unread notices and lists them with their text', async () => {
  mockApi(responses)
  renderWithApi(<NoticesButton />)

  await userEvent.click(
    await screen.findByRole('button', { name: 'Avisos, 2 não lidos' }),
  )

  const panel = screen.getByRole('dialog', { name: 'Avisos' })
  const items = within(panel).getAllByRole('listitem')
  expect(items[0]).toHaveTextContent(
    /A fatura do Cartão Banco B fecha em 15\/12Valor até agora: R\$.378,87\./,
  )
  expect(items[1]).toHaveTextContent('Safari · iPhone entrou na sua conta.')
  expect(within(items[0]!).getByRole('img', { name: 'Não lido' })).toBeVisible()
  expect(within(items[2]!).queryByRole('img', { name: 'Não lido' })).toBeNull()
})

test('marks a notice as read when it is opened, or all of them at once', async () => {
  const sent = mockApi(responses)
  renderWithApi(<NoticesButton />)
  await userEvent.click(await screen.findByRole('button', { name: /Avisos/ }))

  await userEvent.click(screen.getByRole('link', { name: /fecha em 15\/12/ }))
  await userEvent.click(screen.getByRole('button', { name: /Avisos/ }))
  await userEvent.click(
    screen.getByRole('button', { name: 'Marcar todos como lidos' }),
  )

  await waitFor(() =>
    expect(sent.map((request) => request.path)).toEqual([
      '/api/notifications/closing/read',
      '/api/notifications/read',
    ]),
  )
})

test('says when there is nothing to see', async () => {
  mockApi({ '/api/notifications': [200, []] })
  renderWithApi(<NoticesButton />)

  await userEvent.click(await screen.findByRole('button', { name: 'Avisos' }))

  expect(screen.getByText('Nenhum aviso por enquanto.')).toBeInTheDocument()
})

test('names the connection in the sync notices and opens the settings', async () => {
  mockApi({
    '/api/notifications': [
      200,
      [
        notice('stale', 'syncStale', false, {
          topic: 'sync',
          subject: 'Inter',
          amount: null,
          date: '2026-12-18',
        }),
        notice('secret', 'clientSecretExpiring', false, {
          topic: 'authorization',
          subject: '',
          amount: null,
          date: '2027-01-05',
        }),
      ],
    ],
  })
  renderWithApi(<NoticesButton />)
  await userEvent.click(await screen.findByRole('button', { name: /Avisos/ }))

  const panel = screen.getByRole('dialog', { name: 'Avisos' })
  expect(
    within(panel).getByRole('link', {
      name: /Inter: sem dados novos desde 18\/12/,
    }),
  ).toHaveAttribute('href', '/settings')
  expect(
    within(panel).getByRole('link', {
      name: /Client Secret da Pluggy válido até 05\/01/,
    }),
  ).toHaveAttribute('href', '/settings')
})
