import createClient, { type Middleware } from 'openapi-fetch'
import { pt } from '@/i18n/pt'
import type { components, paths } from './schema'

export type Schemas = components['schemas']

type ErrorKey = Extract<keyof typeof pt, `error.${string}`>

/** An error answered by the API, with the text to show and the fields it refers to. */
export class ApiError extends Error {
  readonly status: number
  readonly messageKey: ErrorKey

  constructor(status: number, body: unknown) {
    const problem = (body ?? {}) as {
      code?: string
      errors?: Record<string, string[]>
    }
    const code = Object.values(problem.errors ?? {})[0]?.[0] ?? problem.code
    const key = `error.${code}`
    super(code ?? `HTTP ${status}`)
    this.status = status
    this.messageKey = key in pt ? (key as ErrorKey) : 'error.unknown'
  }
}

export function errorKey(error: unknown): ErrorKey {
  return error instanceof ApiError ? error.messageKey : 'error.network'
}

const antiforgery: Middleware = {
  onRequest({ request }) {
    const token = /(?:^|; )XSRF-TOKEN=([^;]*)/.exec(document.cookie)?.[1]
    if (token && request.method !== 'GET') {
      request.headers.set('X-XSRF-TOKEN', decodeURIComponent(token))
    }
    return request
  },
  async onResponse({ response }) {
    if (!response.ok) {
      throw new ApiError(
        response.status,
        await response
          .clone()
          .json()
          .catch(() => null),
      )
    }
  },
}

export const api = createClient<paths>({
  baseUrl: window.location.origin,
  // Looked up on each call, so the tests can replace it
  fetch: (request) => globalThis.fetch(request),
})
api.use(antiforgery)

/** The middleware already threw when the request failed, so here the data always exists. */
export async function read<T>(request: Promise<{ data?: T }>): Promise<T> {
  return (await request).data as T
}
