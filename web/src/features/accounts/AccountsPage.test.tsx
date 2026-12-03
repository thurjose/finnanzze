import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { i18n } from '@/i18n'
import { mockApi, renderWithApi } from '@/test/api'
import { AccountsPage } from './AccountsPage'

const card = {
  id: 'c',
  name: 'Cartão',
  type: 'creditCard',
  currencyCode: 'BRL',
  openingBalance: -100,
  balance: -250.5,
}

beforeEach(() => i18n.changeLanguage('pt'))
afterEach(() => vi.unstubAllGlobals())

test('creates the first account with a negative opening balance', async () => {
  const sent = mockApi({
    'GET /api/accounts': [200, []],
    'POST /api/accounts': [201, {}],
  })
  renderWithApi(<AccountsPage />)
  expect(await screen.findByText(/Nenhuma conta ainda/)).toBeInTheDocument()

  await userEvent.click(screen.getByRole('button', { name: 'Nova conta' }))
  await userEvent.keyboard('Carteira')
  await userEvent.selectOptions(screen.getByLabelText('Tipo'), 'Dinheiro')
  await userEvent.type(screen.getByLabelText('Saldo inicial'), '1050')
  await userEvent.click(screen.getByLabelText('O saldo é negativo'))
  await userEvent.click(screen.getByRole('button', { name: 'Salvar' }))

  await waitFor(() =>
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument(),
  )
  expect(sent).toEqual([
    {
      path: '/api/accounts',
      body: {
        name: 'Carteira',
        type: 'cash',
        currencyCode: 'BRL',
        openingBalance: -10.5,
      },
    },
  ])
})

test('edits only what can change, keeping the sign of the balance', async () => {
  const sent = mockApi({
    '/api/accounts': [200, [card]],
    '/api/accounts/c': [200, card],
  })
  renderWithApi(<AccountsPage />)

  await userEvent.click(await screen.findByRole('button', { name: /Cartão/ }))
  expect(screen.queryByLabelText('Tipo')).not.toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Salvar' }))

  await waitFor(() =>
    expect(sent).toEqual([
      {
        path: '/api/accounts/c',
        body: { name: 'Cartão', openingBalance: -100 },
      },
    ]),
  )
})

test('asks before deleting, and explains the refusal', async () => {
  const sent = mockApi({
    '/api/accounts': [200, [card]],
    'DELETE /api/accounts/c': [409, { code: 'account.has_transactions' }],
  })
  renderWithApi(<AccountsPage />)
  await userEvent.click(await screen.findByRole('button', { name: /Cartão/ }))

  await userEvent.click(screen.getByRole('button', { name: 'Excluir' }))
  expect(sent).toHaveLength(0)
  await userEvent.click(
    screen.getByRole('button', { name: 'Confirmar exclusão' }),
  )

  expect(await screen.findByRole('alert')).toHaveTextContent('tem lançamentos')
})
