import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { json, mockApi, renderApp, signInBeforeRender, student } from './testUtils'

describe('Logout (SCRUM-516 / SCRUM-559)', () => {
  it('calls the API with the refresh token, clears the tokens and redirects to the login page', async () => {
    signInBeforeRender()
    const calls = mockApi({
      'GET /api/users/me': () => json(200, student),
      'POST /api/auth/logout': () => json(204),
    })
    renderApp('/')

    const user = userEvent.setup()
    await user.click(await screen.findByRole('button', { name: 'Odjava' }))

    expect(await screen.findByRole('heading', { name: 'Prijava' })).toBeInTheDocument()
    expect(screen.getByText('Odjavljeni ste.')).toBeInTheDocument()
    expect(calls.find((c) => c.path === '/api/auth/logout')?.body).toEqual({ refreshToken: 'refresh-1' })
    expect(sessionStorage.getItem('student-surveys.tokens')).toBeNull()
  })

  it('still logs out locally when the API call fails', async () => {
    signInBeforeRender()
    mockApi({
      'GET /api/users/me': () => json(200, student),
      'POST /api/auth/logout': () => {
        throw new TypeError('Failed to fetch')
      },
    })
    renderApp('/')

    await userEvent.setup().click(await screen.findByRole('button', { name: 'Odjava' }))

    expect(await screen.findByRole('heading', { name: 'Prijava' })).toBeInTheDocument()
    expect(sessionStorage.getItem('student-surveys.tokens')).toBeNull()
  })

  it('does not show the home page again after logging out', async () => {
    signInBeforeRender()
    mockApi({
      'GET /api/users/me': () => json(200, student),
      'POST /api/auth/logout': () => json(204),
    })
    const { unmount } = renderApp('/')
    await userEvent.setup().click(await screen.findByRole('button', { name: 'Odjava' }))
    await screen.findByRole('heading', { name: 'Prijava' })
    unmount()

    renderApp('/')

    expect(await screen.findByRole('heading', { name: 'Prijava' })).toBeInTheDocument()
    expect(screen.queryByText(/Prijavljeni ste kao/)).not.toBeInTheDocument()
  })
})
