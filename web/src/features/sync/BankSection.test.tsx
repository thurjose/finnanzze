import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { i18n } from '@/i18n'
import { mockApi, renderWithApi } from '@/test/api'
import { BankSection } from './BankSection'

const checking = {
  id: 'ext-1',
  name: 'Conta Corrente',
  suggestedType: 'checking',
  numberEnd: '56-7',
  currencyCode: 'BRL',
  balance: 1520.37,
  choice: 'pending',
  accountId: null,
}
const connection = {
  id: 'conn-1',
  name: 'Inter',
  itemId: 'item-1',
  consentExpiresOn: '2027-12-22',
  historyFrom: '2025-12-22',
  status: 'UPDATED',
  pluggyUpdatedAt: null,
  lastSyncedAt: '2026-12-21T15:00:00Z',
  lastError: null,
  accounts: [checking],
}
const wallet = {
  id: 'acc-1',
  name: 'Carteira',
  type: 'cash',
  currencyCode: 'BRL',
  openingBalance: 0,
  balance: 0,
}
const responses: Parameters<typeof mockApi>[0] = {
  '/api/bank-connections': [
    200,
    { isConfigured: true, connections: [connection] },
  ],
  '/api/accounts': [200, [wallet]],
  'PUT /api/bank-connections/conn-1/accounts/ext-1': [
    200,
    {
      ...connection,
      accounts: [{ ...checking, choice: 'linked', accountId: 'acc-1' }],
    },
  ],
  'POST /api/bank-connections': [
    201,
    { ...connection, id: 'conn-2', name: 'Bradesco', accounts: [] },
  ],
  'POST /api/bank-connections/conn-1/sync': [
    200,
    { ...connection, lastError: 'ITEM_NOT_FOUND' },
  ],
}

beforeEach(() => i18n.changeLanguage('pt'))
afterEach(() => vi.unstubAllGlobals())

test('explains what is missing when Pluggy is not set up on the server', async () => {
  mockApi({
    '/api/bank-connections': [200, { isConfigured: false, connections: [] }],
  })
  renderWithApi(<BankSection />)

  expect(await screen.findByText(/configure o Client ID/)).toBeInTheDocument()
  expect(
    screen.queryByRole('button', { name: 'Conectar um banco' }),
  ).not.toBeInTheDocument()
})

test('lists the connection with its accounts waiting for a choice', async () => {
  mockApi(responses)
  renderWithApi(<BankSection />)

  const card = await screen.findByRole('article', { name: 'Inter' })
  expect(within(card).getByText('Conta Corrente (56-7)')).toBeInTheDocument()
  expect(
    within(card).getByText('Escolha o que fazer com esta conta'),
  ).toBeInTheDocument()
  expect(
    within(card).getByText(/autorização até 22\/12\/2027/),
  ).toBeInTheDocument()
})

test('links a Pluggy account to an account of the user', async () => {
  const sent = mockApi(responses)
  renderWithApi(<BankSection />)

  await userEvent.click(
    await screen.findByRole('button', { name: 'Usar uma conta minha' }),
  )
  const dialog = screen.getByRole('dialog')
  await userEvent.selectOptions(
    within(dialog).getByLabelText('Conta'),
    'Carteira',
  )
  await userEvent.click(
    within(dialog).getByRole('button', { name: 'Usar uma conta minha' }),
  )

  await waitFor(() =>
    expect(sent).toEqual([
      {
        path: '/api/bank-connections/conn-1/accounts/ext-1',
        body: { action: 'link', accountId: 'acc-1' },
      },
    ]),
  )
  expect(await screen.findByText('Entra em Carteira')).toBeInTheDocument()
})

test('creates an account from the Pluggy account', async () => {
  const sent = mockApi(responses)
  renderWithApi(<BankSection />)

  await userEvent.click(
    await screen.findByRole('button', { name: 'Criar conta' }),
  )

  await waitFor(() =>
    expect(sent).toEqual([
      {
        path: '/api/bank-connections/conn-1/accounts/ext-1',
        body: { action: 'create' },
      },
    ]),
  )
})

test('adds a connection with 12 months of history by default', async () => {
  const sent = mockApi(responses)
  renderWithApi(<BankSection />)

  await userEvent.click(
    await screen.findByRole('button', { name: 'Conectar um banco' }),
  )
  const dialog = screen.getByRole('dialog')
  await userEvent.type(within(dialog).getByLabelText('Nome'), 'Bradesco')
  await userEvent.type(within(dialog).getByLabelText('Item ID'), ' item-2 ')
  await userEvent.click(within(dialog).getByRole('button', { name: 'Salvar' }))

  await waitFor(() => expect(sent).toHaveLength(1))
  expect(sent[0]).toMatchObject({
    path: '/api/bank-connections',
    body: { name: 'Bradesco', itemId: 'item-2', historyMonths: 12 },
  })
  expect(
    await screen.findByRole('article', { name: 'Bradesco' }),
  ).toBeInTheDocument()
})

test('shows the failure kept on the connection after a sync', async () => {
  mockApi(responses)
  renderWithApi(<BankSection />)

  await userEvent.click(
    await screen.findByRole('button', { name: 'Buscar agora' }),
  )

  expect(
    await screen.findByText(/falhou \(ITEM_NOT_FOUND\)/),
  ).toBeInTheDocument()
})
