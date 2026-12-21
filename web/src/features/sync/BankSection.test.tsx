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
  '/api/pluggy/settings': [200, { clientSecretExpiresOn: '2027-06-19' }],
  'PUT /api/pluggy/settings': [200, { clientSecretExpiresOn: null }],
  'PUT /api/bank-connections/conn-1/item': [
    200,
    { ...connection, itemId: 'item-new', consentExpiresOn: '2028-01-10' },
  ],
  '/api/bank-connections/conn-1/runs': [
    200,
    [
      {
        id: 'run-2',
        trigger: 'webhook',
        startedAt: '2026-12-21T15:00:00Z',
        finishedAt: '2026-12-21T15:00:04Z',
        imported: 0,
        merged: 0,
        errorCode: 'ITEM_NOT_FOUND',
      },
      {
        id: 'run-1',
        trigger: 'manual',
        startedAt: '2026-12-20T13:30:00Z',
        finishedAt: '2026-12-20T13:30:09Z',
        imported: 12,
        merged: 2,
        errorCode: null,
      },
    ],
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

test('shows when the Client Secret ends and turns its notices off', async () => {
  const sent = mockApi(responses)
  renderWithApi(<BankSection />)

  expect(
    await screen.findByText('Client Secret válido até 19/06/2027'),
  ).toBeInTheDocument()
  await userEvent.click(screen.getAllByRole('button', { name: 'Editar' })[0]!)
  const dialog = screen.getByRole('dialog')
  expect(within(dialog).getByLabelText('Vale até')).toHaveValue('2027-06-19')
  await userEvent.click(within(dialog).getByLabelText('Avisar antes de vencer'))
  await userEvent.click(within(dialog).getByRole('button', { name: 'Salvar' }))

  await waitFor(() =>
    expect(sent).toEqual([
      { path: '/api/pluggy/settings', body: { clientSecretExpiresOn: null } },
    ]),
  )
  expect(
    await screen.findByText('Informe até quando o Client Secret vale'),
  ).toBeInTheDocument()
})

test('renews a connection with the new item', async () => {
  const sent = mockApi(responses)
  renderWithApi(<BankSection />)

  await userEvent.click(await screen.findByRole('button', { name: 'Renovar' }))
  const dialog = screen.getByRole('dialog', { name: 'Renovar Inter' })
  await userEvent.type(
    within(dialog).getByLabelText('Item ID novo'),
    ' item-new ',
  )
  await userEvent.clear(within(dialog).getByLabelText('A autorização vence em'))
  await userEvent.type(
    within(dialog).getByLabelText('A autorização vence em'),
    '2028-01-10',
  )
  await userEvent.click(within(dialog).getByRole('button', { name: 'Salvar' }))

  await waitFor(() =>
    expect(sent).toEqual([
      {
        path: '/api/bank-connections/conn-1/item',
        body: { itemId: 'item-new', consentExpiresOn: '2028-01-10' },
      },
    ]),
  )
  expect(
    await screen.findByText(/autorização até 10\/01\/2028/),
  ).toBeInTheDocument()
})

test('reads the history of syncs only when opened', async () => {
  mockApi(responses)
  renderWithApi(<BankSection />)
  const fetch = vi.mocked(globalThis.fetch)

  const card = await screen.findByRole('article', { name: 'Inter' })
  const asked = () =>
    fetch.mock.calls.some(([request]) =>
      (request as Request).url.endsWith('/runs'),
    )
  expect(asked()).toBe(false)
  await userEvent.click(within(card).getByText('Histórico de sincronizações'))

  expect(
    await within(card).findByText('12 novas, 2 juntadas'),
  ).toBeInTheDocument()
  expect(within(card).getByText('Falhou (ITEM_NOT_FOUND)')).toBeInTheDocument()
  expect(within(card).getByText('Aviso da Pluggy')).toBeInTheDocument()
  // 13:30 UTC is 10:30 in São Paulo
  expect(within(card).getByText('20/12/2026, 10:30')).toBeInTheDocument()
})
