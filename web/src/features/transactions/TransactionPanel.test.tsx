import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { i18n } from '@/i18n'
import { mockApi, renderWithApi } from '@/test/api'
import { TransactionPanel } from './TransactionPanel'

const transaction = {
  id: 't',
  accountId: 'a',
  categoryId: 'food',
  amount: -48.9,
  date: '2026-12-02',
  description: 'iFood',
  transferId: null,
  installmentPurchaseId: null,
  installmentNumber: null,
  installmentCount: null,
}
const category = (id: string, name: string, kind: string) => ({
  id,
  name,
  kind,
  icon: 'house',
  color: '#5A6B85',
})
const responses: Parameters<typeof mockApi>[0] = {
  '/api/categories': [
    200,
    [
      category('food', 'Alimentação', 'expense'),
      category('pay', 'Salário', 'income'),
    ],
  ],
  '/api/transactions/t': [200, {}],
  '/api/transfers/x': [200, {}],
}

beforeEach(() => i18n.changeLanguage('pt'))
afterEach(() => vi.unstubAllGlobals())

test('turns an expense into income, with a category of the new type', async () => {
  const sent = mockApi(responses)
  const onClose = vi.fn()
  renderWithApi(
    <TransactionPanel transaction={transaction} onClose={onClose} />,
  )
  await waitFor(() =>
    expect(screen.getByLabelText('Categoria')).toHaveDisplayValue(
      'Alimentação',
    ),
  )

  await userEvent.click(screen.getByRole('radio', { name: 'Entrada' }))
  expect(screen.getByLabelText('Categoria')).toHaveDisplayValue('Sem categoria')
  await userEvent.selectOptions(screen.getByLabelText('Categoria'), 'Salário')
  await userEvent.click(screen.getByRole('button', { name: 'Salvar' }))
  // A new category also brings the offer of a rule (D-065)
  await userEvent.click(
    await screen.findByRole('button', { name: 'Agora não' }),
  )

  await waitFor(() => expect(onClose).toHaveBeenCalled())
  expect(sent).toEqual([
    {
      path: '/api/transactions/t',
      body: {
        categoryId: 'pay',
        amount: 48.9,
        date: '2026-12-02',
        description: 'iFood',
      },
    },
  ])
})

test('does not let the amount of a transfer change, and offers to undo it', async () => {
  const sent = mockApi(responses)
  const onClose = vi.fn()
  renderWithApi(
    <TransactionPanel
      transaction={{ ...transaction, transferId: 'x' }}
      onClose={onClose}
    />,
  )
  expect(screen.queryByLabelText('Valor')).not.toBeInTheDocument()

  await userEvent.click(
    screen.getByRole('button', { name: 'Desfazer transferência' }),
  )

  await waitFor(() => expect(onClose).toHaveBeenCalled())
  expect(sent.map(({ path }) => path)).toEqual(['/api/transfers/x'])
})

const installment = {
  ...transaction,
  amount: -250,
  description: 'Notebook',
  installmentPurchaseId: 'nb',
  installmentNumber: 1,
  installmentCount: 12,
}

test('locks the date of an installment and deletes only the future ones when asked', async () => {
  const sent = mockApi({
    ...responses,
    '/api/installment-purchases/nb': [204, null],
  })
  const onClose = vi.fn()
  renderWithApi(
    <TransactionPanel transaction={installment} onClose={onClose} />,
  )
  expect(screen.getByLabelText('Data')).toBeDisabled()
  expect(
    screen.queryByRole('button', { name: 'Excluir' }),
  ).not.toBeInTheDocument()

  await userEvent.click(
    screen.getByRole('button', { name: 'Excluir compra parcelada' }),
  )
  await userEvent.click(screen.getByRole('button', { name: 'Só as futuras' }))

  await waitFor(() => expect(onClose).toHaveBeenCalled())
  expect(sent).toEqual([
    {
      path: '/api/installment-purchases/nb',
      query: '?scope=future',
      body: null,
    },
  ])
})

const withMarket = {
  ...responses,
  '/api/categories': [
    200,
    [
      category('food', 'Alimentação', 'expense'),
      category('market', 'Mercado', 'expense'),
      category('pay', 'Salário', 'income'),
    ],
  ],
  'POST /api/category-rules': [201, { rule: {}, categorized: 2 }],
} satisfies Parameters<typeof mockApi>[0]

test('after a change of category, offers a rule with the description and creates it', async () => {
  const sent = mockApi(withMarket)
  const onClose = vi.fn()
  renderWithApi(
    <TransactionPanel
      transaction={{ ...transaction, description: 'PAG*Mercado Bom Preço' }}
      onClose={onClose}
    />,
  )
  await waitFor(() =>
    expect(screen.getByLabelText('Categoria')).toHaveDisplayValue(
      'Alimentação',
    ),
  )

  await userEvent.selectOptions(screen.getByLabelText('Categoria'), 'Mercado')
  await userEvent.click(screen.getByRole('button', { name: 'Salvar' }))

  const text = await screen.findByLabelText('Para descrições com')
  expect(
    screen.getByRole('heading', { name: 'Sempre usar Mercado?' }),
  ).toBeInTheDocument()
  expect(text).toHaveValue('PAG*Mercado Bom Preço')
  expect(onClose).not.toHaveBeenCalled()

  await userEvent.clear(text)
  await userEvent.type(text, 'Mercado Bom')
  await userEvent.click(screen.getByRole('button', { name: 'Criar regra' }))

  expect(
    await screen.findByText('2 transações sem categoria foram categorizadas.'),
  ).toBeInTheDocument()
  expect(sent.map(({ path, body }) => ({ path, body }))).toEqual([
    {
      path: '/api/transactions/t',
      body: {
        categoryId: 'market',
        amount: -48.9,
        date: '2026-12-02',
        description: 'PAG*Mercado Bom Preço',
      },
    },
    {
      path: '/api/category-rules',
      body: { categoryId: 'market', descriptionContains: 'Mercado Bom' },
    },
  ])
  await userEvent.click(screen.getAllByRole('button', { name: 'Fechar' })[1]!)
  expect(onClose).toHaveBeenCalled()
})

test('declining the offer closes without creating a rule', async () => {
  const sent = mockApi(withMarket)
  const onClose = vi.fn()
  renderWithApi(
    <TransactionPanel transaction={transaction} onClose={onClose} />,
  )
  await waitFor(() =>
    expect(screen.getByLabelText('Categoria')).toHaveDisplayValue(
      'Alimentação',
    ),
  )

  await userEvent.selectOptions(screen.getByLabelText('Categoria'), 'Mercado')
  await userEvent.click(screen.getByRole('button', { name: 'Salvar' }))
  await userEvent.click(
    await screen.findByRole('button', { name: 'Agora não' }),
  )

  expect(onClose).toHaveBeenCalled()
  expect(sent.map(({ path }) => path)).toEqual(['/api/transactions/t'])
})

test('closes without an offer when the category did not change or was removed', async () => {
  mockApi(withMarket)
  const onClose = vi.fn()
  renderWithApi(
    <TransactionPanel transaction={transaction} onClose={onClose} />,
  )
  await waitFor(() =>
    expect(screen.getByLabelText('Categoria')).toHaveDisplayValue(
      'Alimentação',
    ),
  )

  await userEvent.clear(screen.getByLabelText('Descrição'))
  await userEvent.type(screen.getByLabelText('Descrição'), 'iFood almoço')
  await userEvent.click(screen.getByRole('button', { name: 'Salvar' }))
  await waitFor(() => expect(onClose).toHaveBeenCalledTimes(1))

  await userEvent.selectOptions(
    screen.getByLabelText('Categoria'),
    'Sem categoria',
  )
  await userEvent.click(screen.getByRole('button', { name: 'Salvar' }))
  await waitFor(() => expect(onClose).toHaveBeenCalledTimes(2))
  expect(screen.queryByText('Para descrições com')).not.toBeInTheDocument()
})
