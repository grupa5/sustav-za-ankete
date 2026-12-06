import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { json, mockApi, problem, renderApp, signInBeforeRender, student, tokens } from './testUtils'

describe('Profile (SCRUM-518)', () => {
  it('saves the new name and username and shows them in the header', async () => {
    signInBeforeRender()
    const calls = mockApi({
      'GET /api/users/me': () => json(200, student),
      'PUT /api/users/me': (call) => json(200, { ...student.user, ...(call.body as object) }),
    })
    renderApp('/profile')

    const user = userEvent.setup()
    const firstName = await screen.findByLabelText('Ime')
    await user.clear(firstName)
    await user.type(firstName, ' Marija ')
    await user.clear(screen.getByLabelText('Korisničko ime'))
    await user.type(screen.getByLabelText('Korisničko ime'), 'marija.anic')
    await user.click(screen.getByRole('button', { name: 'Spremi promjene' }))

    expect(await screen.findByText('Podaci su spremljeni.')).toBeInTheDocument()
    const put = calls.find((c) => c.method === 'PUT')!
    expect(put.body).toEqual({ firstName: 'Marija', lastName: 'Anić', username: 'marija.anic' })
    expect(put.authorization).toBe('Bearer access-1')
    expect(screen.getByText(/Marija Anić · Student/)).toBeInTheDocument()
  })

  it('shows email and JMBAG as read-only data', async () => {
    signInBeforeRender()
    mockApi({ 'GET /api/users/me': () => json(200, student) })
    renderApp('/profile')

    expect(await screen.findByText('ana@algebra.hr')).toBeInTheDocument()
    expect(screen.getByText('0123456789')).toBeInTheDocument()
    expect(screen.queryByLabelText('Email')).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Spremi promjene' })).toBeDisabled()
  })

  it('validates the fields before calling the API', async () => {
    signInBeforeRender()
    const calls = mockApi({ 'GET /api/users/me': () => json(200, student) })
    renderApp('/profile')

    const user = userEvent.setup()
    await user.clear(await screen.findByLabelText('Ime'))
    await user.clear(screen.getByLabelText('Korisničko ime'))
    await user.type(screen.getByLabelText('Korisničko ime'), 'a b')
    await user.click(screen.getByRole('button', { name: 'Spremi promjene' }))

    expect(await screen.findByText('Unesite ime.')).toBeInTheDocument()
    expect(screen.getByText('Korisničko ime smije sadržavati samo slova, brojke te znakove . _ -')).toBeInTheDocument()
    expect(screen.getByLabelText('Ime')).toHaveFocus()
    expect(calls.some((c) => c.method === 'PUT')).toBe(false)
  })

  it('shows a taken username next to the field', async () => {
    signInBeforeRender()
    mockApi({
      'GET /api/users/me': () => json(200, student),
      'PUT /api/users/me': () => problem(409, 'Auth.UsernameTaken', 'Korisničko ime je već zauzeto.'),
    })
    renderApp('/profile')

    const user = userEvent.setup()
    await user.type(await screen.findByLabelText('Korisničko ime'), '2')
    await user.click(screen.getByRole('button', { name: 'Spremi promjene' }))

    expect(await screen.findByText('Korisničko ime je već zauzeto.')).toBeInTheDocument()
    expect(screen.getByLabelText('Korisničko ime')).toHaveAttribute('aria-invalid', 'true')
  })

  it('refreshes an expired access token and retries the save', async () => {
    signInBeforeRender()
    let putCount = 0
    const calls = mockApi({
      'GET /api/users/me': () => json(200, student),
      'PUT /api/users/me': () => (++putCount === 1 ? json(401) : json(200, { ...student.user, lastName: 'Horvat' })),
      'POST /api/auth/refresh': () => json(200, { ...tokens, accessToken: 'access-2', refreshToken: 'refresh-2' }),
    })
    renderApp('/profile')

    const user = userEvent.setup()
    const lastName = await screen.findByLabelText('Prezime')
    await user.clear(lastName)
    await user.type(lastName, 'Horvat')
    await user.click(screen.getByRole('button', { name: 'Spremi promjene' }))

    expect(await screen.findByText('Podaci su spremljeni.')).toBeInTheDocument()
    expect(calls.filter((c) => c.method === 'PUT').map((c) => c.authorization)).toEqual([
      'Bearer access-1',
      'Bearer access-2',
    ])
  })
})
