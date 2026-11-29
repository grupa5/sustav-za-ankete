import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { json, mockApi, problem, renderApp, signInBeforeRender, student, tokens } from './testUtils'

async function submitLogin(email = 'ana@algebra.hr', password = 'tajna1') {
  const user = userEvent.setup()
  await user.type(screen.getByLabelText('Email'), email)
  if (password) await user.type(screen.getByLabelText('Lozinka'), password)
  await user.click(screen.getByRole('button', { name: 'Prijavi se' }))
  return user
}

describe('Login (SCRUM-515 / SCRUM-556)', () => {
  it('logs in, stores the tokens and shows the home page with the signed-in user', async () => {
    const calls = mockApi({
      'POST /api/auth/login': () => json(200, tokens),
      'GET /api/users/me': () => json(200, student),
    })
    renderApp('/login')

    await submitLogin()

    expect(await screen.findByText('Prijavljeni ste kao Ana Anić (Student).')).toBeInTheDocument()
    expect(calls[0].body).toEqual({ email: 'ana@algebra.hr', password: 'tajna1' })
    expect(calls[1].authorization).toBe('Bearer access-1')
    expect(JSON.parse(sessionStorage.getItem('student-surveys.tokens')!)).toEqual({
      accessToken: 'access-1',
      refreshToken: 'refresh-1',
    })
  })

  it('shows the same message for a wrong password or an unknown email', async () => {
    mockApi({ 'POST /api/auth/login': () => problem(401, 'Auth.InvalidCredentials', 'Neispravan email ili lozinka.') })
    renderApp('/login')

    await submitLogin()

    expect(await screen.findByRole('alert')).toHaveTextContent('Neispravan email ili lozinka.')
    expect(screen.getByLabelText('Lozinka')).toHaveValue('')
    expect(sessionStorage.getItem('student-surveys.tokens')).toBeNull()
  })

  it('shows the lockout message with the unlock time after too many attempts', async () => {
    const message =
      'Račun je privremeno zaključan zbog previše neuspjelih prijava. Pokušaj ponovno nakon 2026-11-29 13:06 UTC.'
    mockApi({ 'POST /api/auth/login': () => problem(403, 'Auth.AccountLocked', message) })
    renderApp('/login')

    await submitLogin()

    expect(await screen.findByRole('alert')).toHaveTextContent(message)
  })

  it('tells a deactivated user that the account is deactivated', async () => {
    mockApi({ 'POST /api/auth/login': () => problem(403, 'Auth.AccountDeactivated', 'Račun je deaktiviran.') })
    renderApp('/login')

    await submitLogin()

    expect(await screen.findByRole('alert')).toHaveTextContent('Račun je deaktiviran.')
  })

  it('shows a connection error when the API is unreachable', async () => {
    mockApi({
      'POST /api/auth/login': () => {
        throw new TypeError('Failed to fetch')
      },
    })
    renderApp('/login')

    await submitLogin()

    expect(await screen.findByRole('alert')).toHaveTextContent('Poslužitelj nije dostupan.')
  })

  it('validates the fields before calling the API', async () => {
    const calls = mockApi({})
    renderApp('/login')

    await submitLogin('ana', '')

    expect(screen.getByText('Unesite ispravnu email adresu (npr. ime.prezime@algebra.hr).')).toBeInTheDocument()
    expect(screen.getByText('Unesite lozinku.')).toBeInTheDocument()
    expect(screen.getByLabelText('Email')).toHaveFocus()
    expect(calls).toHaveLength(0)
  })

  it('sends an anonymous visitor of the home page to the login page', async () => {
    mockApi({})
    renderApp('/')

    expect(await screen.findByRole('heading', { name: 'Prijava' })).toBeInTheDocument()
  })

  it('keeps the user signed in after a page reload', async () => {
    signInBeforeRender()
    mockApi({ 'GET /api/users/me': () => json(200, student) })
    renderApp('/')

    expect(await screen.findByText('Prijavljeni ste kao Ana Anić (Student).')).toBeInTheDocument()
  })

  it('refreshes an expired access token once and continues', async () => {
    signInBeforeRender()
    const calls = mockApi({
      'GET /api/users/me': (call) => (call.authorization === 'Bearer access-2' ? json(200, student) : json(401)),
      'POST /api/auth/refresh': () => json(200, { ...tokens, accessToken: 'access-2', refreshToken: 'refresh-2' }),
    })
    renderApp('/')

    expect(await screen.findByText('Prijavljeni ste kao Ana Anić (Student).')).toBeInTheDocument()
    expect(calls.filter((c) => c.path === '/api/auth/refresh')).toHaveLength(1)
    expect(calls.find((c) => c.path === '/api/auth/refresh')?.body).toEqual({ refreshToken: 'refresh-1' })
    expect(JSON.parse(sessionStorage.getItem('student-surveys.tokens')!).refreshToken).toBe('refresh-2')
  })

  it('goes to the login page when the stored session can no longer be refreshed', async () => {
    signInBeforeRender()
    mockApi({
      'GET /api/users/me': () => json(401),
      'POST /api/auth/refresh': () => problem(401, 'Auth.InvalidRefreshToken', 'Refresh token nije valjan ili je istekao.'),
    })
    renderApp('/')

    expect(await screen.findByRole('heading', { name: 'Prijava' })).toBeInTheDocument()
    expect(sessionStorage.getItem('student-surveys.tokens')).toBeNull()
  })

  it('sends a signed-in user away from the login page', async () => {
    signInBeforeRender()
    mockApi({ 'GET /api/users/me': () => json(200, student) })
    renderApp('/login')

    expect(await screen.findByText('Prijavljeni ste kao Ana Anić (Student).')).toBeInTheDocument()
  })
})
