import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { i18n } from '@/i18n'
import { currentDate } from '@/lib/format'
import { mockApi, renderWithApi } from '@/test/api'
import { CardsPage } from './CardsPage'

const card = {
  accountId: 'card',
  name: 'Cartão Banco B',
  currencyCode: 'BRL',
  limit: 6000,
  closingDay: 25,
  dueDay: 5,
  usedLimit: 1500,
}
const bill = (
  id: string,
  month: number,
  status: string,
  total: number,
  paid = 0,
) => ({
  id,
  accountId: 'card',
  closingDate: `2026-${String(month).padStart(2, '0')}-25`,
  dueDate: `2026-${String(month + 1).padStart(2, '0')}-05`,
  status,
  total,
  paid,
})
const responses: Parameters<typeof mockApi>[0] = {
  '/api/credit-cards': [200, [card]],
  '/api/credit-cards/card/bills': [
    200,
    [
      bill('oct', 9, 'paid', 300, 300),
      bill('nov', 10, 'closed', 509.81, 100),
      bill('dec', 11, 'open', 78.87),
      bill('jan', 12, 'future', 0),
    ],
  ],
  '/api/installment-purchases': [
    200,
    [
      {
        id: 'nb',
        accountId: 'card',
        description: 'Notebook',
        total: 3000,
        count: 12,
        chargedCount: 3,
        remaining: 2250,
      },
    ],
  ],
  '/api/accounts': [
    200,
    [
      { id: 'card', name: 'Cartão Banco B', type: 'creditCard' },
      { id: 'bank', name: 'Banco A', type: 'checking' },
    ],
  ],
  '/api/transactions': [200, { items: [] }],
  'POST /api/bills/nov/payments': [201, {}],
}

beforeEach(() => i18n.changeLanguage('pt'))
afterEach(() => vi.unstubAllGlobals())

test('shows the open bill, the used limit and the installments in progress', async () => {
  mockApi(responses)
  renderWithApi(<CardsPage />)

  expect(await screen.findByText('R$ 78,87')).toBeInTheDocument()
  expect(
    screen.getByText('Limite usado: R$ 1.500,00 de R$ 6.000,00'),
  ).toBeInTheDocument()
  expect(screen.getByText('Notebook')).toBeInTheDocument()
  expect(
    screen.getByRole('img', { name: '3 de 12 parcelas cobradas' }),
  ).toBeInTheDocument()
})

test('shows the bill to pay and the open one, but not an empty future bill', async () => {
  mockApi(responses)
  renderWithApi(<CardsPage />)

  const bars = await screen.findAllByRole('listitem')
  expect(bars.map((bar) => bar.textContent)).toEqual([
    '510nova pagar',
    '79dezaberta',
  ])
})

test('pays a closed bill with what is missing, from an account that is not a card', async () => {
  const sent = mockApi(responses)
  renderWithApi(<CardsPage />)
  await userEvent.click(await screen.findByRole('button', { name: /a pagar/ }))

  const panel = await screen.findByRole('dialog', { name: 'Fatura fechada' })
  expect(within(panel).getByLabelText('Valor')).toHaveDisplayValue(/409,81/)
  await waitFor(() =>
    expect(within(panel).getByLabelText('Pagar com')).toHaveDisplayValue(
      'Banco A',
    ),
  )
  expect(within(panel).getAllByRole('option')).toHaveLength(1)
  await userEvent.click(
    within(panel).getByRole('button', { name: 'Registrar pagamento' }),
  )

  await waitFor(() => expect(sent).toHaveLength(1))
  expect(sent[0]).toEqual({
    path: '/api/bills/nov/payments',
    body: {
      fromAccountId: 'bank',
      amount: 409.81,
      date: currentDate(),
      description: 'Pagamento da fatura',
    },
  })
})

test('asks to configure a card that has no limit yet', async () => {
  mockApi({
    ...responses,
    '/api/credit-cards': [
      200,
      [{ ...card, limit: null, closingDay: null, dueDay: null }],
    ],
  })
  renderWithApi(<CardsPage />)

  expect(
    await screen.findByRole('button', { name: 'Configurar cartão' }),
  ).toBeInTheDocument()
})
