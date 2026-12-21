import { screen, within } from '@testing-library/react'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { i18n } from '@/i18n'
import { mockApi, renderWithApi } from '@/test/api'
import { HomePage } from './HomePage'

const summary = {
  month: '2026-12-01',
  today: '2026-12-15',
  income: 2000,
  expenses: 1000,
  previousExpenses: 1250,
  categories: [
    { categoryId: 'food', amount: 750 },
    { categoryId: null, amount: 250 },
  ],
  uncategorized: 2,
}
const bill = (id: string, due: string, status: string, total: number) => ({
  id,
  accountId: 'card',
  closingDate: due,
  dueDate: due,
  status,
  total,
  paid: 0,
})
const responses: Parameters<typeof mockApi>[0] = {
  '/api/summary': [200, summary],
  '/api/categories': [
    200,
    [
      {
        id: 'food',
        name: 'Alimentação',
        kind: 'expense',
        icon: 'utensils',
        color: '#B7791F',
      },
    ],
  ],
  '/api/accounts': [
    200,
    [{ id: 'bank', name: 'Banco A', type: 'checking', currencyCode: 'BRL' }],
  ],
  '/api/transactions': [
    200,
    {
      items: [
        {
          id: 't',
          accountId: 'bank',
          categoryId: 'food',
          amount: -48.9,
          date: '2026-12-14',
          description: 'iFood',
          transferId: null,
          installmentPurchaseId: null,
          installmentNumber: null,
          installmentCount: null,
        },
      ],
      page: 1,
      pageSize: 5,
      totalItems: 1,
    },
  ],
  '/api/credit-cards': [
    200,
    [
      {
        accountId: 'card',
        name: 'Cartão Banco B',
        currencyCode: 'BRL',
        limit: 5000,
        closingDay: 25,
        dueDay: 5,
        usedLimit: 1000,
      },
    ],
  ],
  '/api/credit-cards/card/bills': [
    200,
    [
      bill('nov', '2026-12-05', 'closed', 500),
      bill('dec', '2027-01-05', 'open', 378.87),
      bill('jan', '2027-02-05', 'future', 300),
      bill('feb', '2027-03-05', 'future', 0),
    ],
  ],
  '/api/installment-purchases': [200, []],
  '/api/review': [
    200,
    {
      uncategorized: [],
      transfers: [],
      ambiguous: [],
      unmatched: [],
      count: 0,
    },
  ],
}

beforeEach(() => i18n.changeLanguage('pt'))
afterEach(() => vi.unstubAllGlobals())

test('shows the balance of the month and how much of the income already went out', async () => {
  mockApi(responses)
  renderWithApi(<HomePage />)

  expect(await screen.findByText('Saldo de dezembro')).toBeInTheDocument()
  expect(screen.getByText(/1\.000,00$/, { selector: 'p' })).toBeInTheDocument()
  expect(
    screen.getByRole('img', {
      name: 'Você já gastou 50% do que entrou, e o mês está em 48%.',
    }),
  ).toBeInTheDocument()
  expect(
    screen.getByText('20% menos saídas que em novembro até aqui'),
  ).toBeInTheDocument()
})

test('says when no money came in yet, instead of a ruler', async () => {
  mockApi({
    ...responses,
    '/api/summary': [200, { ...summary, income: 0, previousExpenses: 0 }],
  })
  renderWithApi(<HomePage />)

  expect(
    await screen.findByText('Ainda não entrou dinheiro este mês.'),
  ).toBeInTheDocument()
  expect(screen.queryByText(/até aqui/)).not.toBeInTheDocument()
})

test('lists the spending per category, including what has no category', async () => {
  mockApi(responses)
  renderWithApi(<HomePage />)

  const block = (
    await screen.findByRole('heading', { name: 'Gastos por categoria' })
  ).closest('section')!
  const rows = await within(block).findAllByRole('listitem')
  expect(rows.map((row) => row.textContent)).toEqual([
    expect.stringMatching(/^Alimentação75%R\$.750,00$/),
    expect.stringMatching(/^Sem categoria25%R\$.250,00$/),
  ])
})

test('points to the transactions to review and shows the latest ones', async () => {
  mockApi(responses)
  renderWithApi(<HomePage />)

  expect(
    await screen.findByRole('link', {
      name: /2 lançamentos sem categoria este mês/,
    }),
  ).toHaveAttribute('href', '/transactions')
  expect(await screen.findByText('iFood')).toBeInTheDocument()
})

test('projects the open bill and the next ones that installments fill', async () => {
  mockApi(responses)
  renderWithApi(<HomePage />)

  expect(
    await screen.findByRole('img', {
      name: /^Faturas: jan R\$.378,87, fev R\$.300,00$/,
    }),
  ).toBeInTheDocument()
  expect(
    screen.getByText('Limite usado: R$ 1.000,00 de R$ 5.000,00'),
  ).toBeInTheDocument()
})

test('leads to the review only when something waits there', async () => {
  mockApi({
    ...responses,
    '/api/review': [
      200,
      {
        uncategorized: [],
        transfers: [],
        ambiguous: [],
        unmatched: [],
        count: 3,
      },
    ],
  })
  renderWithApi(<HomePage />)

  expect(
    await screen.findByRole('link', { name: /3 itens para revisar/ }),
  ).toHaveAttribute('href', '/review')
})

test('has no review card when nothing waits', async () => {
  mockApi(responses)
  renderWithApi(<HomePage />)

  expect(await screen.findByText('iFood')).toBeInTheDocument()
  expect(
    screen.queryByRole('link', { name: /para revisar/ }),
  ).not.toBeInTheDocument()
})
