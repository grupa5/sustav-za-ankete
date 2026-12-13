import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { admin, json, mockApi, problem, renderApp, signInBeforeRender, student } from './testUtils'

const importer = { ...admin, permissions: [...admin.permissions, 'users.import'] }

const csv = 'email;ime;prezime;jmbag;uloga\nana.anic@algebra.hr;Ana;Anić;0036512345;Student\nne-email;Ivo;Ivić;;Student'

const report = {
  importedCount: 1,
  rejectedCount: 1,
  imported: [
    {
      line: 2,
      id: 'new-user-1',
      email: 'ana.anic@algebra.hr',
      username: 'ana.anic',
      firstName: 'Ana',
      lastName: 'Anić',
      role: 'Student',
      temporaryPassword: 'Tmp7pass2xyz',
    },
  ],
  rejected: [{ line: 3, email: 'ne-email', reason: 'Neispravan email.' }],
}

function csvFile(content = csv) {
  return new File([content], 'korisnici.csv', { type: 'text/csv' })
}

describe('User import (SCRUM-561)', () => {
  it('uploads the file and shows imported users and rejected rows', async () => {
    signInBeforeRender()
    const calls = mockApi({
      'GET /api/users/me': () => json(200, importer),
      'POST /api/users/import': () => json(200, report),
    })
    renderApp('/users/import')
    const user = userEvent.setup()

    await user.upload(await screen.findByLabelText('CSV datoteka'), csvFile())
    await user.click(screen.getByRole('button', { name: 'Uvezi korisnike' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Uvezeno korisnika: 1. Odbijeno redaka: 1.')
    expect(screen.getByRole('region', { name: 'Uvezeni korisnici (1)' })).toHaveTextContent('Tmp7pass2xyz')
    expect(screen.getByText('Neispravan email.')).toBeInTheDocument()
    expect(calls.find((c) => c.method === 'POST')?.body).toEqual({ content: csv })
  })

  it('shows the API error when the file cannot be imported', async () => {
    signInBeforeRender()
    mockApi({
      'GET /api/users/me': () => json(200, importer),
      'POST /api/users/import': () =>
        problem(400, 'UserImport.MissingColumns', 'U prvom retku nedostaju stupci: jmbag.'),
    })
    renderApp('/users/import')
    const user = userEvent.setup()

    await user.upload(await screen.findByLabelText('CSV datoteka'), csvFile())
    await user.click(screen.getByRole('button', { name: 'Uvezi korisnike' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('U prvom retku nedostaju stupci: jmbag.')
  })

  it('asks for a file before sending anything', async () => {
    signInBeforeRender()
    const calls = mockApi({ 'GET /api/users/me': () => json(200, importer) })
    renderApp('/users/import')

    await userEvent.setup().click(await screen.findByRole('button', { name: 'Uvezi korisnike' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Odaberite CSV datoteku.')
    expect(calls.some((c) => c.method === 'POST')).toBe(false)
  })

  it('does not send an empty file', async () => {
    signInBeforeRender()
    const calls = mockApi({ 'GET /api/users/me': () => json(200, importer) })
    renderApp('/users/import')
    const user = userEvent.setup()

    await user.upload(await screen.findByLabelText('CSV datoteka'), csvFile('  \n'))
    await user.click(screen.getByRole('button', { name: 'Uvezi korisnike' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Datoteka je prazna.')
    expect(calls.some((c) => c.method === 'POST')).toBe(false)
  })

  it('shows the import link only to users with the permission', async () => {
    signInBeforeRender()
    mockApi({ 'GET /api/users/me': () => json(200, importer) })
    renderApp('/')

    expect(await screen.findByRole('link', { name: 'Uvoz korisnika' })).toBeInTheDocument()
  })

  it('sends users without the permission back to the home page', async () => {
    signInBeforeRender()
    mockApi({ 'GET /api/users/me': () => json(200, student) })
    renderApp('/users/import')

    expect(await screen.findByText('Prijavljeni ste kao Ana Anić (Student).')).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Uvoz korisnika' })).not.toBeInTheDocument()
  })
})
