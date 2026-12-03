import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import type { ReactNode } from 'react'
import { MemoryRouter } from 'react-router'
import { vi } from 'vitest'

/** Answers each request with the JSON registered for its path, and keeps what was sent. */
export function mockApi(
  responses: Record<string, [status: number, body: unknown]>,
) {
  const sent: { path: string; query?: string; body: unknown }[] = []
  vi.stubGlobal(
    'fetch',
    vi.fn(async (request: Request) => {
      const { pathname: path, search } = new URL(request.url)
      if (request.method !== 'GET') {
        sent.push({
          path,
          // Left out when empty, so most tests can ignore it
          ...(search && { query: search }),
          body: await request.json().catch(() => null),
        })
      }
      const [status, body] = responses[`${request.method} ${path}`] ??
        responses[path] ?? [404, {}]
      // A 204 cannot have a body
      return status === 204
        ? new Response(null, { status })
        : Response.json(body, { status })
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
