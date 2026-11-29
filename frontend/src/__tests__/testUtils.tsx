import { render } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { vi } from 'vitest'
import App from '../App'

export const apiUrl = 'http://api.test'

export interface FetchCall {
  method: string
  path: string
  body: unknown
  authorization: string | null
}

type Handler = (call: FetchCall) => Response | Promise<Response>

export function json(status: number, body?: unknown): Response {
  return new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
  })
}

export function problem(status: number, code: string, title: string): Response {
  return json(status, { status, title, code })
}

/** Replaces fetch; handlers are keyed by "METHOD /path". Returns the list of calls made. */
export function mockApi(handlers: Record<string, Handler>): FetchCall[] {
  const calls: FetchCall[] = []

  vi.stubGlobal(
    'fetch',
    vi.fn(async (input: string, init: RequestInit = {}) => {
      const headers = (init.headers ?? {}) as Record<string, string>
      const call: FetchCall = {
        method: init.method ?? 'GET',
        path: input.replace(apiUrl, ''),
        body: init.body ? JSON.parse(init.body as string) : undefined,
        authorization: headers.Authorization ?? null,
      }
      calls.push(call)

      const handler = handlers[`${call.method} ${call.path}`]
      if (!handler) throw new Error(`Unexpected request: ${call.method} ${call.path}`)
      return handler(call)
    }),
  )

  return calls
}

export function renderApp(path = '/') {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <App />
    </MemoryRouter>,
  )
}
