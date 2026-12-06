import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { admin, json, mockApi, problem, renderApp, signInBeforeRender, student } from './testUtils'

const users = { users: [admin.user, student.user] }

describe('Role assignment (SCRUM-517)', () => {
  it('lets an admin change the role of another user', async () => {
    signInBeforeRender()
    const calls = mockApi({
      'GET /api/users/me': () => json(200, admin),
      'GET /api/users': () => json(200, users),
      [`PUT /api/users/${student.user.id}/role`]: () =>
        json(200, { ...student.user, role: 'StudentAssociationMember' }),
    })
    renderApp('/users')

    const select = await screen.findByLabelText('Uloga za Ana Anić')
    await userEvent.setup().selectOptions(select, 'StudentAssociationMember')

    expect(await screen.findByRole('status')).toHaveTextContent('Ana Anić sada ima ulogu: Član studentske udruge.')
    expect(select).toHaveValue('StudentAssociationMember')
    expect(calls.find((c) => c.method === 'PUT')?.body).toEqual({ role: 'StudentAssociationMember' })
  })

  it('does not let the admin change their own role', async () => {
    signInBeforeRender()
    mockApi({
      'GET /api/users/me': () => json(200, admin),
      'GET /api/users': () => json(200, users),
    })
    renderApp('/users')

    expect(await screen.findByLabelText('Uloga za Ivo Ivić')).toBeDisabled()
    expect(screen.getByLabelText('Uloga za Ana Anić')).toBeEnabled()
  })

  it('only allows the administrator role for users without a JMBAG', async () => {
    signInBeforeRender()
    const otherAdmin = { ...admin.user, id: 'other-admin', firstName: 'Petra', lastName: 'Perić' }
    mockApi({
      'GET /api/users/me': () => json(200, admin),
      'GET /api/users': () => json(200, { users: [admin.user, otherAdmin] }),
    })
    renderApp('/users')

    const select = await screen.findByLabelText('Uloga za Petra Perić')
    expect(within(select).getByRole('option', { name: 'Student' })).toBeDisabled()
    expect(within(select).getByRole('option', { name: 'Administrator' })).toBeEnabled()
  })

  it('shows the API error and keeps the old role when the change fails', async () => {
    signInBeforeRender()
    mockApi({
      'GET /api/users/me': () => json(200, admin),
      'GET /api/users': () => json(200, users),
      [`PUT /api/users/${student.user.id}/role`]: () => problem(404, 'User.NotFound', 'Korisnik nije pronađen.'),
    })
    renderApp('/users')

    const select = await screen.findByLabelText('Uloga za Ana Anić')
    await userEvent.setup().selectOptions(select, 'Admin')

    expect(await screen.findByRole('alert')).toHaveTextContent('Korisnik nije pronađen.')
    expect(select).toHaveValue('Student')
  })

  it('sends users without the permission back to the home page', async () => {
    signInBeforeRender()
    mockApi({ 'GET /api/users/me': () => json(200, student) })
    renderApp('/users')

    expect(await screen.findByText('Prijavljeni ste kao Ana Anić (Student).')).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Korisnici' })).not.toBeInTheDocument()
  })

  it('shows the Korisnici link only to admins', async () => {
    signInBeforeRender()
    mockApi({ 'GET /api/users/me': () => json(200, admin) })
    renderApp('/')

    expect(await screen.findByRole('link', { name: 'Korisnici' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Moj profil' })).toBeInTheDocument()
  })
})
