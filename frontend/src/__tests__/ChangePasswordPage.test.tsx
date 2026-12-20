import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { json, mockApi, problem, renderApp, signInBeforeRender, student, tokens } from './testUtils'

const changed = { changedAt: '2026-12-07T12:00:00Z', revokedSessions: 0 }

const studentWithPassword = { ...student, permissions: [...student.permissions, 'profile.change-password'] }

const field = (label: string) => screen.getByLabelText(label, { selector: 'input' })

async function fillForm(current: string, next: string, confirm: string) {
  const user = userEvent.setup()
  await screen.findByLabelText('Trenutna lozinka', { selector: 'input' })
  if (current) await user.type(field('Trenutna lozinka'), current)
  if (next) await user.type(field('Nova lozinka'), next)
  if (confirm) await user.type(field('Potvrda nove lozinke'), confirm)
  await user.click(screen.getByRole('button', { name: 'Promijeni lozinku' }))
}

describe('Change password (SCRUM-519)', () => {
  it('changes the password, clears the form and keeps the user signed in', async () => {
    signInBeforeRender()
    const calls = mockApi({
      'GET /api/users/me': () => json(200, studentWithPassword),
      'PUT /api/users/me/password': () => json(200, changed),
    })
    renderApp('/change-password')

    await fillForm('secret1', 'novaLozinka1', 'novaLozinka1')

    expect(await screen.findByText('Lozinka je promijenjena.')).toBeInTheDocument()
    const put = calls.find((c) => c.method === 'PUT')!
    expect(put.body).toEqual({ currentPassword: 'secret1', newPassword: 'novaLozinka1' })
    expect(put.authorization).toBe('Bearer access-1')
    expect(field('Trenutna lozinka')).toHaveValue('')
    expect(field('Nova lozinka')).toHaveValue('')
    expect(field('Potvrda nove lozinke')).toHaveValue('')
    expect(screen.getByRole('heading', { name: 'Promjena lozinke' })).toBeInTheDocument()
    expect(screen.getByText(/Ana Anić · Student/)).toBeInTheDocument()
  })

  it('shows field errors returned by the server next to the fields', async () => {
    signInBeforeRender()
    mockApi({
      'GET /api/users/me': () => json(200, studentWithPassword),
      'PUT /api/users/me/password': () =>
        json(400, {
          title: 'One or more validation errors occurred.',
          code: 'Validation.Failed',
          errors: { NewPassword: ['Lozinka može imati najviše 128 znakova.'] },
        }),
    })
    renderApp('/change-password')

    await fillForm('secret1', 'novaLozinka1', 'novaLozinka1')

    expect(await screen.findByText('Lozinka može imati najviše 128 znakova.')).toBeInTheDocument()
    expect(screen.getByText('Provjerite označena polja.')).toBeInTheDocument()
  })

  it('opens the page from the header link', async () => {
    signInBeforeRender()
    mockApi({ 'GET /api/users/me': () => json(200, studentWithPassword) })
    renderApp('/')

    const user = userEvent.setup()
    await user.click(await screen.findByRole('link', { name: 'Promjena lozinke' }))

    expect(await screen.findByRole('heading', { name: 'Promjena lozinke' })).toBeInTheDocument()
  })

  it('hides the link and the page without the permission', async () => {
    signInBeforeRender()
    mockApi({ 'GET /api/users/me': () => json(200, student) })
    renderApp('/change-password')

    expect(await screen.findByRole('heading', { name: /Dobrodošli/ })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Promjena lozinke' })).not.toBeInTheDocument()
  })

  it('validates empty fields before calling the API', async () => {
    signInBeforeRender()
    const calls = mockApi({ 'GET /api/users/me': () => json(200, studentWithPassword) })
    renderApp('/change-password')

    await fillForm('', '', '')

    expect(await screen.findByText('Unesite trenutnu lozinku.')).toBeInTheDocument()
    expect(screen.getByText('Unesite novu lozinku.')).toBeInTheDocument()
    expect(screen.getByText('Ponovite novu lozinku.')).toBeInTheDocument()
    expect(field('Trenutna lozinka')).toHaveFocus()
    expect(calls.some((c) => c.method === 'PUT')).toBe(false)
  })

  it('does not send the form when the confirmation does not match', async () => {
    signInBeforeRender()
    const calls = mockApi({ 'GET /api/users/me': () => json(200, studentWithPassword) })
    renderApp('/change-password')

    await fillForm('secret1', 'novaLozinka1', 'novaLozinka2')

    expect(await screen.findByText('Lozinke se ne podudaraju.')).toBeInTheDocument()
    expect(field('Potvrda nove lozinke')).toHaveAttribute('aria-invalid', 'true')
    expect(calls.some((c) => c.method === 'PUT')).toBe(false)
  })

  it('does not send a new password shorter than 5 characters', async () => {
    signInBeforeRender()
    const calls = mockApi({ 'GET /api/users/me': () => json(200, studentWithPassword) })
    renderApp('/change-password')

    await fillForm('secret1', 'abcd', 'abcd')

    expect(await screen.findByText('Lozinka mora imati najmanje 5 znakova.')).toBeInTheDocument()
    expect(calls.some((c) => c.method === 'PUT')).toBe(false)
  })

  it('does not send a new password equal to the current one', async () => {
    signInBeforeRender()
    const calls = mockApi({ 'GET /api/users/me': () => json(200, studentWithPassword) })
    renderApp('/change-password')

    await fillForm('secret1', 'secret1', 'secret1')

    expect(await screen.findByText('Nova lozinka mora se razlikovati od trenutne.')).toBeInTheDocument()
    expect(calls.some((c) => c.method === 'PUT')).toBe(false)
  })

  it('shows a wrong current password next to that field and keeps the user signed in', async () => {
    signInBeforeRender()
    const calls = mockApi({
      'GET /api/users/me': () => json(200, studentWithPassword),
      'PUT /api/users/me/password': () =>
        problem(400, 'Password.InvalidCurrentPassword', 'Trenutna lozinka nije ispravna.'),
    })
    renderApp('/change-password')

    await fillForm('krivo1', 'novaLozinka1', 'novaLozinka1')

    expect(await screen.findByText('Trenutna lozinka nije ispravna.')).toBeInTheDocument()
    expect(field('Trenutna lozinka')).toHaveAttribute('aria-invalid', 'true')
    expect(screen.getByRole('heading', { name: 'Promjena lozinke' })).toBeInTheDocument()
    expect(calls.some((c) => c.path === '/api/auth/refresh')).toBe(false)
  })

  it('refreshes an expired access token and retries the change', async () => {
    signInBeforeRender()
    let putCount = 0
    const calls = mockApi({
      'GET /api/users/me': () => json(200, studentWithPassword),
      'PUT /api/users/me/password': () => (++putCount === 1 ? json(401) : json(200, changed)),
      'POST /api/auth/refresh': () => json(200, { ...tokens, accessToken: 'access-2', refreshToken: 'refresh-2' }),
    })
    renderApp('/change-password')

    await fillForm('secret1', 'novaLozinka1', 'novaLozinka1')

    expect(await screen.findByText('Lozinka je promijenjena.')).toBeInTheDocument()
    expect(calls.filter((c) => c.method === 'PUT').map((c) => c.authorization)).toEqual([
      'Bearer access-1',
      'Bearer access-2',
    ])
  })
})
