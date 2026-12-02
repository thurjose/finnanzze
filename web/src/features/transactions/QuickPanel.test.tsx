import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { i18n } from '@/i18n'
import { currentDate } from '@/lib/format'
import { mockApi, renderWithApi } from '@/test/api'
import { QuickPanel } from './QuickPanel'

const category = (id: string, name: string, kind = 'expense') => ({
  id,
  name,
  kind,
  icon: 'house',
  color: '#5A6B85',
})

const responses: Parameters<typeof mockApi>[0] = {
  '/api/accounts': [
    200,
    [
      { id: 'a', name: 'Banco A', currencyCode: 'BRL' },
      { id: 'b', name: 'Banco B', currencyCode: 'BRL' },
    ],
  ],
  '/api/categories': [
    200,
    [
      category('home', 'Moradia'),
      category('food', 'Alimentação'),
      category('pay', 'Salário', 'income'),
    ],
  ],
  '/api/categories/frequent': [200, ['food']],
  'POST /api/transactions': [201, {}],
}

beforeEach(async () => {
  localStorage.clear()
  await i18n.changeLanguage('pt')
})
afterEach(() => vi.unstubAllGlobals())

test('saves an expense with amount and category, filling in the rest', async () => {
  const sent = mockApi(responses)
  const onClose = vi.fn()
  renderWithApi(<QuickPanel onClose={onClose} />)

  expect(screen.getByLabelText('Valor')).toHaveFocus()
  await userEvent.keyboard('4890')
  await userEvent.click(
    await screen.findByRole('radio', { name: 'Alimentação' }),
  )
  await userEvent.click(screen.getByRole('button', { name: 'Salvar' }))

  await waitFor(() => expect(onClose).toHaveBeenCalled())
  expect(sent).toEqual([
    {
      path: '/api/transactions',
      body: {
        accountId: 'a',
        categoryId: 'food',
        amount: -48.9,
        date: currentDate(),
        description: 'Alimentação',
      },
    },
  ])
})

test('shows the most used category first, and only the ones of the chosen type', async () => {
  mockApi(responses)
  renderWithApi(<QuickPanel onClose={vi.fn()} />)

  const group = await screen.findByRole('radiogroup', { name: 'Categoria' })
  await waitFor(() => expect(group).toHaveTextContent(/^AlimentaçãoMoradia$/))

  await userEvent.click(screen.getByRole('radio', { name: 'Entrada' }))
  expect(group).toHaveTextContent(/^Salário$/)
})

test('remembers the last account used', async () => {
  localStorage.setItem('finnanzze.lastAccount', 'b')
  mockApi(responses)
  renderWithApi(<QuickPanel onClose={vi.fn()} />)

  await userEvent.click(screen.getByRole('button', { name: 'Mais campos' }))

  await waitFor(() =>
    expect(screen.getByLabelText('Conta')).toHaveDisplayValue('Banco B'),
  )
})

test('fills in the form from the text, without saving anything', async () => {
  const sent = mockApi({
    ...responses,
    '/api/quick-text': [200, { amount: 35.1, description: 'pix da Ana' }],
  })
  renderWithApi(<QuickPanel onClose={vi.fn()} />)
  await userEvent.click(
    screen.getByRole('button', { name: 'Escrever em texto' }),
  )
  await userEvent.type(
    screen.getByLabelText('Escreva o lançamento'),
    'pix da Ana +35,10',
  )
  await userEvent.click(screen.getByRole('button', { name: 'Preencher' }))

  expect(await screen.findByLabelText('Descrição')).toHaveValue('pix da Ana')
  expect(screen.getByLabelText('Valor')).toHaveDisplayValue(/35,10/)
  expect(screen.getByRole('radio', { name: 'Entrada' })).toBeChecked()
  expect(sent.map(({ path }) => path)).toEqual(['/api/quick-text'])
})
