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
