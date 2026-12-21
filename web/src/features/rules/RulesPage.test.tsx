import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { i18n } from '@/i18n'
import { mockApi, renderWithApi } from '@/test/api'
import { RulesPage } from './RulesPage'

const category = (id: string, name: string, kind: string) => ({
  id,
  name,
  kind,
  icon: 'house',
  color: '#5A6B85',
})
const rule = (id: string, position: number, conditions: object) => ({
  id,
  categoryId: 'food',
  position,
  descriptionContains: null,
  descriptionStartsWith: null,
  counterpartDocument: null,
  accountId: null,
  direction: null,
  minAmount: null,
  maxAmount: null,
  ...conditions,
})
const rules = [
  rule('r1', 0, {
    descriptionContains: 'ifood',
    direction: 'expense',
    maxAmount: 50,
  }),
  rule('r2', 1, {
    categoryId: 'pay',
    counterpartDocument: '12345678901',
    accountId: 'a',
  }),
  rule('r3', 2, { descriptionStartsWith: 'uber', minAmount: 10 }),
]
const mapping = (
  pluggyCategoryId: string,
  parentId: string | null,
  categoryId: string | null,
  isSuggestion = false,
) => ({
  pluggyCategoryId,
  namePortuguese: `pt ${pluggyCategoryId}`,
  nameEnglish: `en ${pluggyCategoryId}`,
  parentId,
  categoryId,
  isSuggestion,
})
const responses: Parameters<typeof mockApi>[0] = {
  '/api/categories': [
    200,
    [
      category('food', 'Alimentação', 'expense'),
      category('pay', 'Salário', 'income'),
    ],
  ],
  '/api/accounts': [200, [{ id: 'a', name: 'Inter', currencyCode: 'BRL' }]],
  'GET /api/category-rules': [200, rules],
  '/api/category-mappings': [
    200,
    [
      mapping('05000000', null, 'food', true),
      mapping('05010000', '05000000', 'food'),
      mapping('05010001', '05010000', null),
      mapping('07000000', null, 'pay'),
    ],
  ],
}

beforeEach(() => i18n.changeLanguage('pt'))
afterEach(() => vi.unstubAllGlobals())

async function ruleRows() {
  const list = await screen.findByRole('list', { name: 'Regras' })
  return within(list).getAllByRole('listitem')
}

test('lists the rules in order with their conditions', async () => {
  mockApi(responses)
  renderWithApi(<RulesPage />)

  const items = await ruleRows()
  // The names of the categories and accounts arrive in their own requests
  await waitFor(() => expect(items[1]).toHaveTextContent('Inter'))
  expect(items[0]).toHaveTextContent(
    '1Alimentaçãocontém "ifood" · saídas · até R$ 50,00',
  )
  expect(items[1]).toHaveTextContent('2SalárioCPF/CNPJ 12345678901 · Inter')
  expect(items[2]).toHaveTextContent(
    '3Alimentaçãocomeça com "uber" · a partir de R$ 10,00',
  )
})

test('creates a rule with the conditions filled in and tells how many it categorized', async () => {
  const sent = mockApi({
    ...responses,
    'POST /api/category-rules': [
      201,
      {
        rule: rule('r4', 0, { descriptionContains: 'padaria' }),
        categorized: 3,
      },
    ],
  })
  renderWithApi(<RulesPage />)

  await userEvent.click(
    await screen.findByRole('button', { name: 'Nova regra' }),
  )
  await waitFor(() =>
    expect(
      within(screen.getByRole('dialog')).getByRole('option', {
        name: 'Alimentação',
      }),
    ).toBeInTheDocument(),
  )
  await userEvent.selectOptions(screen.getByLabelText('Categoria'), 'food')
  await userEvent.type(screen.getByLabelText('A descrição contém'), ' Padaria ')
  await userEvent.selectOptions(screen.getByLabelText('Conta'), 'a')
  await userEvent.click(screen.getByRole('radio', { name: 'Saída' }))
  await userEvent.click(screen.getByLabelText('Valor máximo'))
  await userEvent.keyboard('3000')
  await userEvent.click(screen.getByRole('button', { name: 'Salvar' }))

  expect(
    await screen.findByText('3 transações sem categoria foram categorizadas.'),
  ).toBeInTheDocument()
  expect(sent).toEqual([
    {
      path: '/api/category-rules',
      body: {
        categoryId: 'food',
        descriptionContains: 'Padaria',
        descriptionStartsWith: null,
        counterpartDocument: null,
        accountId: 'a',
        direction: 'expense',
        minAmount: null,
        maxAmount: 30,
      },
    },
  ])
})

test('shows the text of a validation error and keeps the panel open', async () => {
  mockApi({
    ...responses,
    'POST /api/category-rules': [
      400,
      { errors: { CounterpartDocument: ['rule.invalid_document'] } },
    ],
  })
  renderWithApi(<RulesPage />)

  await userEvent.click(
    await screen.findByRole('button', { name: 'Nova regra' }),
  )
  await waitFor(() =>
    expect(
      within(screen.getByRole('dialog')).getByRole('option', {
        name: 'Alimentação',
      }),
    ).toBeInTheDocument(),
  )
  await userEvent.selectOptions(screen.getByLabelText('Categoria'), 'food')
  await userEvent.type(
    screen.getByLabelText('CPF ou CNPJ da outra parte'),
    '123',
  )
  await userEvent.click(screen.getByRole('button', { name: 'Salvar' }))

  expect(await screen.findByRole('alert')).toHaveTextContent(
    'Digite um CPF (11 números) ou um CNPJ (14 números).',
  )
  expect(screen.getByRole('dialog')).toBeInTheDocument()
})

test('moves a rule up and down, sending every rule in the new order', async () => {
  const sent = mockApi({
    ...responses,
    'PUT /api/category-rules/order': [200, [rules[1], rules[0], rules[2]]],
  })
  renderWithApi(<RulesPage />)

  expect(
    await screen.findByRole('button', { name: 'Subir a regra 1' }),
  ).toBeDisabled()
  expect(
    screen.getByRole('button', { name: 'Descer a regra 3' }),
  ).toBeDisabled()

  await userEvent.click(screen.getByRole('button', { name: 'Subir a regra 2' }))
  await waitFor(async () =>
    expect((await ruleRows())[0]).toHaveTextContent(/^1Salário/),
  )
  await userEvent.click(
    screen.getByRole('button', { name: 'Descer a regra 2' }),
  )

  await waitFor(() => expect(sent).toHaveLength(2))
  expect(sent).toEqual([
    { path: '/api/category-rules/order', body: { ids: ['r2', 'r1', 'r3'] } },
    { path: '/api/category-rules/order', body: { ids: ['r2', 'r3', 'r1'] } },
  ])
})

test('deletes a rule after the confirmation', async () => {
  const sent = mockApi({
    ...responses,
    'DELETE /api/category-rules/r1': [204, null],
  })
  renderWithApi(<RulesPage />)

  await userEvent.click(
    await screen.findByRole('button', { name: /contém "ifood"/ }),
  )
  await userEvent.click(screen.getByRole('button', { name: 'Excluir' }))
  await userEvent.click(
    screen.getByRole('button', { name: 'Confirmar exclusão' }),
  )

  await waitFor(() =>
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument(),
  )
  expect(sent).toEqual([{ path: '/api/category-rules/r1', body: null }])
})

test('shows the Pluggy tree with the suggestions, and sends the category or the review', async () => {
  const sent = mockApi({
    ...responses,
    'PUT /api/category-mappings/05010000': [
      200,
      mapping('05010000', '05000000', null),
    ],
    'PUT /api/category-mappings/05010001': [
      200,
      mapping('05010001', '05010000', 'pay'),
    ],
  })
  renderWithApi(<RulesPage />)

  const section = await screen.findByRole('region', {
    name: 'Categorias da Pluggy',
  })
  const parent = await within(section).findByLabelText(
    'Categoria para pt 05000000',
  )
  expect(parent).toHaveDisplayValue('Alimentação')
  // Only the parent keeps the suggestion of the app
  expect(within(section).getAllByText('sugestão')).toHaveLength(1)
  expect(
    within(section).getByText('pt 05000000').parentElement,
  ).toHaveTextContent('pt 05000000sugestão')
  // The children are inside the parent's item, indented by level
  const parentItem = parent.closest('li')!
  expect(
    within(parentItem).getByLabelText('Categoria para pt 05010001'),
  ).toHaveDisplayValue('Mandar para a revisão')

  await userEvent.selectOptions(
    within(section).getByLabelText('Categoria para pt 05010000'),
    'Mandar para a revisão',
  )
  await userEvent.selectOptions(
    within(section).getByLabelText('Categoria para pt 05010001'),
    'Salário',
  )

  await waitFor(() => expect(sent).toHaveLength(2))
  expect(sent).toEqual([
    { path: '/api/category-mappings/05010000', body: { categoryId: null } },
    { path: '/api/category-mappings/05010001', body: { categoryId: 'pay' } },
  ])
})

test('shows the names of Pluggy in English when the interface is in English', async () => {
  await i18n.changeLanguage('en')
  mockApi(responses)
  renderWithApi(<RulesPage />)

  expect(await screen.findByText('en 07000000')).toBeInTheDocument()
  expect(screen.queryByText('pt 07000000')).not.toBeInTheDocument()
})

test('explains when Pluggy is not set up and keeps the rules working', async () => {
  mockApi({
    ...responses,
    '/api/category-mappings': [409, { code: 'sync.not_configured' }],
  })
  renderWithApi(<RulesPage />)

  const section = await screen.findByRole('region', {
    name: 'Categorias da Pluggy',
  })
  expect(await within(section).findByRole('alert')).toHaveTextContent(
    'A Pluggy não está configurada no servidor.',
  )
  expect(await ruleRows()).toHaveLength(3)
  expect(screen.getByRole('button', { name: 'Nova regra' })).toBeEnabled()
})
