import { describe, expect, it } from 'vitest'
import { ApiError, apiRequest } from '../api/client'
import { json, mockApi } from './testUtils'

describe('API client', () => {
  it('reads the code and the Croatian title from a ProblemDetails response', async () => {
    mockApi({ 'POST /x': () => json(409, { title: 'Korisničko ime je već zauzeto.', code: 'Auth.UsernameTaken' }) })

    const error = await apiRequest('/x', { method: 'POST', body: {} }).catch((e: unknown) => e)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 409, code: 'Auth.UsernameTaken', message: 'Korisničko ime je već zauzeto.' })
  })

  it('normalizes PascalCase validation keys from model binding to camelCase', async () => {
    mockApi({ 'POST /x': () => json(400, { title: 'One or more validation errors occurred.', errors: { RefreshToken: ['required'] } }) })

    const error = (await apiRequest('/x', { method: 'POST', body: {} }).catch((e: unknown) => e)) as ApiError

    expect(error.fieldErrors).toEqual({ refreshToken: ['required'] })
    expect(error.code).toBeNull()
  })

  it('handles a 401 without a body', async () => {
    mockApi({ 'GET /x': () => json(401) })

    const error = (await apiRequest('/x').catch((e: unknown) => e)) as ApiError

    expect(error.status).toBe(401)
    expect(error.message).toBe('Niste prijavljeni ili je sesija istekla.')
  })

  it('returns undefined for 204 No Content', async () => {
    mockApi({ 'POST /x': () => json(204) })

    await expect(apiRequest('/x', { method: 'POST', body: {} })).resolves.toBeUndefined()
  })
})
