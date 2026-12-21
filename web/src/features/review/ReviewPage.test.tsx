import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { i18n } from '@/i18n'
import { mockApi, renderWithApi } from '@/test/api'
import { ReviewPage } from './ReviewPage'

const item = (
  id: string,
  amount: number,
  description: string,
  isImported = true,
  accountName = 'Inter',
) => ({
  id,
  accountId: `account-${accountName}`,
  accountName,
  amount,
  currencyCode: 'BRL',
  date: '2026-12-18',
  description,
  isImported,
})
const empty = {
  uncategorized: [],
  transfers: [],
  ambiguous: [],
  unmatched: [],
  count: 0,
}
const review = {
  transfers: [
    {
      outgoing: item('out', -500, 'Pix enviado', true, 'Bradesco'),
      incoming: item('in', 500, 'Pix recebido'),
      samePerson: true,
    },
  ],
  ambiguous: [
    {
      imported: [
        item('imp-1', -30, 'Padaria do bairro'),
        item('imp-2', -30, 'Padaria centro'),
      ],
      manual: [
        item('man-1', -30, 'Pão', false),
        item('man-2', -30, 'Café', false),
      ],
    },
  ],
  uncategorized: [item('unc', -89.9, 'Loja XYZ')],
  unmatched: [item('lone', -15, 'Estacionamento', false)],
  count: 4,
}
const categories = [
  {
    id: 'food',
    name: 'Alimentação',
    kind: 'expense',
    icon: 'utensils',
    color: '#B7791F',
  },
  {
    id: 'salary',
    name: 'Salário',
    kind: 'income',
    icon: 'wallet',
    color: '#2B6CB0',
  },
]
const responses: Parameters<typeof mockApi>[0] = {
  '/api/review': [200, review],
  '/api/categories': [200, categories],
  'POST /api/review/transfers': [204, null],
  'POST /api/review/transfers/dismiss': [204, null],
  'POST /api/review/merges': [204, null],
  'POST /api/review/unmatched/lone/keep': [204, null],
  'POST /api/review/unmatched/man-2/keep': [204, null],
  'PUT /api/transactions/unc': [200, {}],
  'DELETE /api/transactions/lone': [204, null],
}

const section = async (name: string) =>
  (
    await screen.findByRole('heading', { name: new RegExp(`^${name}`) })
  ).closest('section')!

beforeEach(() => i18n.changeLanguage('pt'))
afterEach(() => vi.unstubAllGlobals())

test('says when nothing waits, and hides every section', async () => {
  mockApi({ '/api/review': [200, empty] })
  renderWithApi(<ReviewPage />)

  expect(await screen.findByText('Nada para revisar.')).toBeInTheDocument()
  expect(screen.queryByRole('heading', { level: 2 })).not.toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'Ver lançamentos' })).toHaveAttribute(
    'href',
    '/transactions',
  )
})

test('shows each kind of item in its own section', async () => {
  mockApi(responses)
  renderWithApi(<ReviewPage />)

  const headings = await screen.findAllByRole('heading', { level: 2 })
  expect(headings.map((heading) => heading.textContent)).toEqual([
    'Transferências entre suas contas1',
    'Lançamentos para juntar1',
    'Sem categoria1',
    'Lançamentos sem par no banco1',
  ])
  const transfers = await section('Transferências')
  expect(within(transfers).getByText('−R$ 500,00')).toBeInTheDocument()
  expect(
    within(transfers).getByText('Bradesco · 18/12/2026'),
  ).toBeInTheDocument()
  expect(
    within(transfers).getByText('Mesmo CPF ou CNPJ nos dois lados'),
  ).toBeInTheDocument()
})

test('hides a section without items', async () => {
  mockApi({
    ...responses,
    '/api/review': [200, { ...empty, unmatched: review.unmatched, count: 1 }],
  })
  renderWithApi(<ReviewPage />)

  expect(await screen.findByText('Estacionamento')).toBeInTheDocument()
  expect(screen.getAllByRole('heading', { level: 2 })).toHaveLength(1)
})

test('confirms a transfer with both sides', async () => {
  const sent = mockApi(responses)
  renderWithApi(<ReviewPage />)

  await userEvent.click(
    await screen.findByRole('button', { name: 'É transferência' }),
  )

  await waitFor(() =>
    expect(sent).toContainEqual({
      path: '/api/review/transfers',
      body: { outgoingId: 'out', incomingId: 'in' },
    }),
  )
})

test('dismisses a pair that is not a transfer', async () => {
  const sent = mockApi(responses)
  renderWithApi(<ReviewPage />)

  await userEvent.click(
    await screen.findByRole('button', { name: 'Não é transferência' }),
  )

  await waitFor(() =>
    expect(sent).toContainEqual({
      path: '/api/review/transfers/dismiss',
      body: { outgoingId: 'out', incomingId: 'in' },
    }),
  )
})

test('merges the manual and the imported transaction the user picked', async () => {
  const sent = mockApi(responses)
  renderWithApi(<ReviewPage />)

  const merges = await section('Lançamentos para juntar')
  const merge = within(merges).getByRole('button', { name: 'Juntar' })
  expect(merge).toBeDisabled()

  const mine = within(merges).getByRole('group', { name: 'Seus lançamentos' })
  const bank = within(merges).getByRole('group', { name: 'Do banco' })
  await userEvent.click(within(mine).getByRole('radio', { name: /Café/ }))
  expect(merge).toBeDisabled()
  await userEvent.click(
    within(bank).getByRole('radio', { name: /Padaria centro/ }),
  )
  await userEvent.click(merge)

  await waitFor(() =>
    expect(sent).toContainEqual({
      path: '/api/review/merges',
      body: { manualId: 'man-2', importedId: 'imp-2' },
    }),
  )
})

test('keeps the chosen manual transaction of a group without a pair', async () => {
  const sent = mockApi(responses)
  renderWithApi(<ReviewPage />)

  const merges = await section('Lançamentos para juntar')
  await userEvent.click(within(merges).getByRole('radio', { name: /Café/ }))
  await userEvent.click(
    within(merges).getByRole('button', { name: 'Manter o meu sem par' }),
  )

  await waitFor(() =>
    expect(sent).toContainEqual({
      path: '/api/review/unmatched/man-2/keep',
      body: null,
    }),
  )
})

test('gives a category with the update of the transaction', async () => {
  const sent = mockApi(responses)
  renderWithApi(<ReviewPage />)

  const select = await screen.findByRole('combobox', {
    name: 'Categoria de Loja XYZ',
  })
  // An expense only offers the categories of expenses
  expect(
    await within(select).findByRole('option', { name: 'Alimentação' }),
  ).toBeInTheDocument()
  expect(
    within(select).queryByRole('option', { name: 'Salário' }),
  ).not.toBeInTheDocument()
  await userEvent.selectOptions(select, 'food')
  await userEvent.click(
    within(await section('Sem categoria')).getByRole('button', {
      name: 'Salvar',
    }),
  )

  await waitFor(() =>
    expect(sent).toContainEqual({
      path: '/api/transactions/unc',
      body: {
        categoryId: 'food',
        amount: -89.9,
        date: '2026-12-18',
        description: 'Loja XYZ',
      },
    }),
  )
})

test('keeps or deletes a manual transaction without a pair', async () => {
  const sent = mockApi(responses)
  renderWithApi(<ReviewPage />)

  const unmatched = await section('Lançamentos sem par no banco')
  await userEvent.click(
    within(unmatched).getByRole('button', { name: 'Manter' }),
  )
  await waitFor(() =>
    expect(sent).toContainEqual({
      path: '/api/review/unmatched/lone/keep',
      body: null,
    }),
  )

  await userEvent.click(
    within(unmatched).getByRole('button', { name: 'Excluir' }),
  )
  expect(sent.some(({ path }) => path === '/api/transactions/lone')).toBe(false)
  await userEvent.click(
    within(unmatched).getByRole('button', { name: 'Confirmar exclusão' }),
  )
  await waitFor(() =>
    expect(sent).toContainEqual({ path: '/api/transactions/lone', body: null }),
  )
})

test('shows the text of the error the API answers', async () => {
  mockApi({
    ...responses,
    'POST /api/review/transfers': [400, { code: 'review.invalid_pair' }],
  })
  renderWithApi(<ReviewPage />)

  await userEvent.click(
    await screen.findByRole('button', { name: 'É transferência' }),
  )

  expect(await screen.findByRole('alert')).toHaveTextContent(
    'Estes dois lançamentos não formam mais uma transferência.',
  )
})
