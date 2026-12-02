import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { i18n } from '@/i18n'
import { mockApi, renderWithApi } from '@/test/api'
import { CategoriesPage } from './CategoriesPage'

beforeEach(() => i18n.changeLanguage('pt'))
afterEach(() => vi.unstubAllGlobals())

test('creates an income category with the chosen icon and color', async () => {
  const sent = mockApi({
    'GET /api/categories': [200, []],
    'POST /api/categories': [201, {}],
  })
  renderWithApi(<CategoriesPage />)

  await userEvent.click(
    await screen.findByRole('button', { name: 'Nova categoria' }),
  )
  await userEvent.keyboard('Freelas')
  await userEvent.click(screen.getByRole('radio', { name: 'Entradas' }))
  await userEvent.click(screen.getByRole('radio', { name: 'laptop' }))
  await userEvent.click(screen.getByRole('radio', { name: '#2F8F6B' }))
  await userEvent.click(screen.getByRole('button', { name: 'Salvar' }))

  await waitFor(() =>
    expect(sent).toEqual([
      {
        path: '/api/categories',
        body: {
          name: 'Freelas',
          kind: 'income',
          icon: 'laptop',
          color: '#2F8F6B',
        },
      },
    ]),
  )
})
