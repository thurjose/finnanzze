import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import type { ReactNode } from 'react'
import { MemoryRouter } from 'react-router'
import { vi } from 'vitest'

/** Answers each request with the JSON registered for its path, and keeps what was sent. */
export function mockApi(
  responses: Record<string, [status: number, body: unknown]>,
) {
  const sent: { path: string; body: unknown }[] = []
  vi.stubGlobal(
    'fetch',
    vi.fn(async (request: Request) => {
      const path = new URL(request.url).pathname
      if (request.method !== 'GET') {
        sent.push({ path, body: await request.json().catch(() => null) })
      }
      const [status, body] = responses[`${request.method} ${path}`] ??
        responses[path] ?? [404, {}]
      return Response.json(body, { status })
    }),
  )
  return sent
}

export function renderWithApi(ui: ReactNode, path = '/') {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  })
  return render(
    <QueryClientProvider client={client}>
      <MemoryRouter initialEntries={[path]}>{ui}</MemoryRouter>
    </QueryClientProvider>,
  )
}
