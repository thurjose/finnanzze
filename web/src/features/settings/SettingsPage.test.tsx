import { act, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { i18n } from '@/i18n'
import { mockApi, renderWithApi } from '@/test/api'
import { startAppearance } from './appearance'
import { SettingsPage } from './SettingsPage'

const saved = { theme: 'light', color: 'indigo', language: 'portuguese' }
const notificationSettings: Parameters<typeof mockApi>[0] = {
  '/api/notifications/settings': [
    200,
    { pushAvailable: false, emailAvailable: false, topics: [] },
  ],
  '/api/bank-connections': [200, { isConfigured: false, connections: [] }],
}

beforeEach(async () => {
  localStorage.clear()
  await i18n.changeLanguage('pt')
})
afterEach(() => vi.unstubAllGlobals())

test('changes the page at once and saves the whole choice', async () => {
  const sent = mockApi({ '/api/preferences': [200, saved] })
  renderWithApi(<SettingsPage />)

  await userEvent.click(await screen.findByRole('radio', { name: 'Escuro' }))
  await userEvent.click(screen.getByRole('radio', { name: 'Ameixa' }))

  await waitFor(() =>
    expect(document.documentElement.dataset).toMatchObject({
      mode: 'dark',
      brand: 'plum',
    }),
  )
  expect(sent.at(-1)).toEqual({
    path: '/api/preferences',
    body: { theme: 'dark', color: 'plum', language: 'portuguese' },
  })
})

test('keeps every choice when the user clicks fast', async () => {
  const sent = mockApi({ '/api/preferences': [200, saved] })
  renderWithApi(<SettingsPage />)
  await screen.findByRole('radio', { name: 'Escuro' })
  const options = ['English', 'Escuro', 'Ameixa'].map((name) =>
    screen.getByRole('radio', { name }),
  )

  // All in the same instant, before the page has time to change
  act(() => options.forEach((option) => option.click()))

  await waitFor(() => expect(sent).toHaveLength(3))
  expect(sent.at(-1)?.body).toEqual({
    theme: 'dark',
    color: 'plum',
    language: 'english',
  })
})

test('changes the language of the interface', async () => {
  mockApi({ '/api/preferences': [200, saved] })
  renderWithApi(<SettingsPage />)

  await userEvent.click(await screen.findByRole('radio', { name: 'English' }))

  expect(
    await screen.findByRole('heading', { name: 'Settings' }),
  ).toBeInTheDocument()
})

test('goes back to the previous choice when the server refuses', async () => {
  mockApi({
    ...notificationSettings,
    'GET /api/preferences': [200, saved],
    'PUT /api/preferences': [500, {}],
  })
  renderWithApi(<SettingsPage />)

  await userEvent.click(await screen.findByRole('radio', { name: 'Escuro' }))

  expect(await screen.findByRole('alert')).toBeInTheDocument()
  await waitFor(() =>
    expect(document.documentElement.dataset.mode).toBe('light'),
  )
})

test('opens with the last choice of this device, before asking the server', () => {
  localStorage.setItem(
    'finnanzze.preferences',
    JSON.stringify({ ...saved, theme: 'dark', color: 'teal' }),
  )

  startAppearance()

  expect(document.documentElement.dataset).toMatchObject({
    mode: 'dark',
    brand: 'teal',
  })
})

test('opens the categorization rules, which are not in the menu', async () => {
  mockApi({ ...notificationSettings, '/api/preferences': [200, saved] })
  renderWithApi(<SettingsPage />)

  expect(
    await screen.findByRole('link', { name: 'Regras de categorização' }),
  ).toHaveAttribute('href', '/rules')
})
