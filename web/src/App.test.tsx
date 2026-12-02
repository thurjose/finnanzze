import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { App } from './App'
import { i18n } from './i18n'

const signedOut = {
  needsSetup: false,
  isSignedIn: false,
  email: null,
  twoFactorEnabled: false,
}

/** Answers each request with the JSON registered for its path. */
function mockApi(responses: Record<string, [status: number, body: unknown]>) {
  vi.stubGlobal(
    'fetch',
    vi.fn((request: Request) => {
      const [status, body] = responses[new URL(request.url).pathname] ?? [
        404,
        {},
      ]
      return Promise.resolve(Response.json(body, { status }))
    }),
  )
}

function renderApp() {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  })
  render(
    <QueryClientProvider client={client}>
      <App />
    </QueryClientProvider>,
  )
}

beforeEach(() => i18n.changeLanguage('pt'))
afterEach(() => vi.unstubAllGlobals())

test('asks for the setup code while the instance has no account', async () => {
  mockApi({ '/api/auth/session': [200, { ...signedOut, needsSetup: true }] })
  renderApp()

  expect(
    await screen.findByRole('heading', { name: 'Criar sua conta' }),
  ).toBeInTheDocument()
})

test('translates the error code when the password is wrong', async () => {
  mockApi({
    '/api/auth/session': [200, signedOut],
    '/api/auth/login': [401, { code: 'auth.invalid_credentials' }],
  })
  renderApp()

  await userEvent.type(
    await screen.findByLabelText('E-mail'),
    'owner@finnanzze.example',
  )
  await userEvent.type(screen.getByLabelText('Senha'), 'wrong password')
  await userEvent.click(screen.getByRole('button', { name: 'Entrar' }))

  expect(await screen.findByRole('alert')).toHaveTextContent(
    'E-mail ou senha incorretos.',
  )
})

test('asks for the code when the account has two-factor login', async () => {
  mockApi({
    '/api/auth/session': [200, signedOut],
    '/api/auth/login': [200, { status: 'twoFactorRequired' }],
  })
  renderApp()

  await userEvent.type(
    await screen.findByLabelText('E-mail'),
    'owner@finnanzze.example',
  )
  await userEvent.type(screen.getByLabelText('Senha'), 'correct horse battery')
  await userEvent.click(screen.getByRole('button', { name: 'Entrar' }))

  expect(await screen.findByLabelText('Código')).toBeInTheDocument()
})

test('shows the transactions in the Brazilian format', async () => {
  mockApi({
    '/api/auth/session': [200, { ...signedOut, isSignedIn: true }],
    '/api/accounts': [200, [{ id: 'a', name: 'Banco A', currencyCode: 'BRL' }]],
    '/api/categories': [200, []],
    '/api/transactions': [
      200,
      {
        items: [
          {
            id: 't',
            accountId: 'a',
            categoryId: null,
            amount: -1234.5,
            date: '2026-12-02',
            description: 'Notebook',
            transferId: null,
          },
        ],
        page: 1,
        pageSize: 50,
        totalItems: 1,
      },
    ],
  })
  renderApp()

  expect(await screen.findByText('Notebook')).toBeInTheDocument()
  expect(screen.getByText(/1\.234,50/)).toHaveTextContent('−R$ 1.234,50')
  expect(screen.getByText(/02\/12\/2026/)).toBeInTheDocument()
})
