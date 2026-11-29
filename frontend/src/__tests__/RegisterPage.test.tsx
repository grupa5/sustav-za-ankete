import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { json, mockApi, problem, renderApp } from './testUtils'

const validUser = {
  firstName: 'Ana',
  lastName: 'Anić',
  email: 'ana@algebra.hr',
  username: 'ana',
  jmbag: '0123456789',
  password: '12345',
}

async function fillForm(values: Partial<typeof validUser> = {}) {
  const user = userEvent.setup()
  const data = { ...validUser, ...values }
  const fields: [string, string][] = [
    ['Ime', data.firstName],
    ['Prezime', data.lastName],
    ['Email', data.email],
    ['Korisničko ime', data.username],
    ['JMBAG', data.jmbag],
    ['Lozinka', data.password],
  ]
  for (const [label, value] of fields) {
    if (value) await user.type(screen.getByLabelText(label), value)
  }
  return user
}

describe('Registration (SCRUM-514 / SCRUM-552)', () => {
  it('registers a new student and redirects to the login page', async () => {
    const calls = mockApi({
      'POST /api/auth/register': () => json(201, { id: '1', ...validUser, role: 'Student', createdAt: '' }),
    })
    renderApp('/register')

    const user = await fillForm()
    await user.click(screen.getByRole('button', { name: 'Registriraj se' }))

    expect(await screen.findByRole('heading', { name: 'Prijava' })).toBeInTheDocument()
    expect(screen.getByText('Registracija je uspjela. Sada se možete prijaviti.')).toBeInTheDocument()
    expect(screen.getByLabelText('Email')).toHaveValue('ana@algebra.hr')
    expect(calls).toHaveLength(1)
    expect(calls[0].body).toEqual(validUser)
  })

  it('shows a warning and does not call the API when the password has 4 characters', async () => {
    const calls = mockApi({})
    renderApp('/register')

    const user = await fillForm({ password: '1234' })
    await user.click(screen.getByRole('button', { name: 'Registriraj se' }))

    expect(screen.getByText('Lozinka mora imati najmanje 5 znakova.')).toBeInTheDocument()
    expect(screen.getByLabelText('Lozinka')).toHaveAttribute('aria-invalid', 'true')
    expect(screen.getByLabelText('Lozinka')).toHaveFocus()
    expect(calls).toHaveLength(0)
  })

  it('accepts a password with exactly 5 characters', async () => {
    const calls = mockApi({
      'POST /api/auth/register': () => json(201, { id: '1', ...validUser, role: 'Student', createdAt: '' }),
    })
    renderApp('/register')

    const user = await fillForm({ password: '12345' })
    await user.click(screen.getByRole('button', { name: 'Registriraj se' }))

    expect(await screen.findByRole('heading', { name: 'Prijava' })).toBeInTheDocument()
    expect(calls).toHaveLength(1)
  })

  it.each(['ana', 'ana@', 'ana@algebra', 'ana @algebra.hr'])('rejects the invalid email "%s"', async (email) => {
    const calls = mockApi({})
    renderApp('/register')

    const user = await fillForm({ email })
    await user.click(screen.getByRole('button', { name: 'Registriraj se' }))

    expect(screen.getByText('Unesite ispravnu email adresu (npr. ime.prezime@algebra.hr).')).toBeInTheDocument()
    expect(calls).toHaveLength(0)
  })

  it.each(['012345678', '01234567ab'])('rejects the invalid JMBAG "%s"', async (jmbag) => {
    mockApi({})
    renderApp('/register')

    const user = await fillForm({ jmbag })
    await user.click(screen.getByRole('button', { name: 'Registriraj se' }))

    expect(screen.getByText('JMBAG mora imati točno 10 znamenki.')).toBeInTheDocument()
  })

  it('marks every empty field when the form is submitted empty', async () => {
    mockApi({})
    renderApp('/register')

    await userEvent.setup().click(screen.getByRole('button', { name: 'Registriraj se' }))

    expect(screen.getByText('Unesite ime.')).toBeInTheDocument()
    expect(screen.getByText('Unesite prezime.')).toBeInTheDocument()
    expect(screen.getByText('Unesite email adresu.')).toBeInTheDocument()
    expect(screen.getByText('Unesite korisničko ime.')).toBeInTheDocument()
    expect(screen.getByText('Unesite JMBAG.')).toBeInTheDocument()
    expect(screen.getByText('Unesite lozinku.')).toBeInTheDocument()
    expect(screen.getByLabelText('Ime')).toHaveFocus()
  })

  it.each([
    ['Auth.EmailTaken', 'Korisnik s ovim emailom već postoji.', 'Email'],
    ['Auth.UsernameTaken', 'Korisničko ime je već zauzeto.', 'Korisničko ime'],
    ['Auth.JmbagTaken', 'Korisnik s ovim JMBAG-om već postoji.', 'JMBAG'],
  ])('shows the duplicate error %s next to the field', async (code, message, label) => {
    mockApi({ 'POST /api/auth/register': () => problem(409, code, message) })
    renderApp('/register')

    const user = await fillForm()
    await user.click(screen.getByRole('button', { name: 'Registriraj se' }))

    expect(await screen.findByText(message)).toBeInTheDocument()
    expect(screen.getByLabelText(label)).toHaveAttribute('aria-invalid', 'true')
    expect(screen.getByRole('heading', { name: 'Registracija' })).toBeInTheDocument()
  })

  it('shows API validation errors next to the fields', async () => {
    mockApi({
      'POST /api/auth/register': () =>
        json(400, {
          title: 'One or more validation errors occurred.',
          code: 'Validation.Failed',
          errors: { Email: ["'Email' is not a valid email address."] },
        }),
    })
    renderApp('/register')

    const user = await fillForm()
    await user.click(screen.getByRole('button', { name: 'Registriraj se' }))

    expect(await screen.findByText("'Email' is not a valid email address.")).toBeInTheDocument()
    expect(screen.getByText('Provjerite označena polja.')).toBeInTheDocument()
  })

  it('disables the submit button while the request is running', async () => {
    let finish: (response: Response) => void = () => {}
    mockApi({ 'POST /api/auth/register': () => new Promise<Response>((resolve) => (finish = resolve)) })
    renderApp('/register')

    const user = await fillForm()
    await user.click(screen.getByRole('button', { name: 'Registriraj se' }))

    expect(screen.getByRole('button', { name: 'Registracija…' })).toBeDisabled()
    finish(problem(409, 'Auth.EmailTaken', 'Korisnik s ovim emailom već postoji.'))
    expect(await screen.findByRole('button', { name: 'Registriraj se' })).toBeEnabled()
  })
})
