import { render } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { vi } from 'vitest'
import App from '../App'
import { AuthProvider } from '../auth/AuthProvider'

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
      <AuthProvider>
        <App />
      </AuthProvider>
    </MemoryRouter>,
  )
}

export const tokens = {
  accessToken: 'access-1',
  accessTokenExpiresAt: '2026-11-29T13:00:00Z',
  refreshToken: 'refresh-1',
  refreshTokenExpiresAt: '2026-12-06T12:45:00Z',
  tokenType: 'Bearer',
}

export const student = {
  user: {
    id: '01a2275b-dae7-7efa-b713-16a221c282ef',
    email: 'ana@algebra.hr',
    username: 'ana',
    firstName: 'Ana',
    lastName: 'Anić',
    jmbag: '0123456789',
    role: 'Student',
    isActive: true,
    createdAt: '2026-11-29T12:00:00Z',
  },
  permissions: ['profile.edit-own', 'profile.view-own', 'surveys.view', 'surveys.view-results', 'surveys.vote'],
}

export function signInBeforeRender() {
  sessionStorage.setItem(
    'student-surveys.tokens',
    JSON.stringify({ accessToken: tokens.accessToken, refreshToken: tokens.refreshToken }),
  )
}

export const admin = {
  user: {
    id: '01a2275b-0000-7efa-b713-16a221c282aa',
    email: 'admin@algebra.hr',
    username: 'admin',
    firstName: 'Ivo',
    lastName: 'Ivić',
    jmbag: null,
    role: 'Admin',
    isActive: true,
    createdAt: '2026-11-29T12:00:00Z',
  },
  permissions: ['profile.edit-own', 'profile.view-own', 'surveys.view', 'users.manage-roles', 'users.view'],
}
