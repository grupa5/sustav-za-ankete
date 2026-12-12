import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { toQueryString, type AuditLogEntry } from '../api/auditLogs'
import { admin, json, mockApi, problem, renderApp, signInBeforeRender, student } from './testUtils'

const auditAdmin = {
  ...admin,
  permissions: [...admin.permissions, 'audit-logs.view'],
}

const firstPage = 'page=1&pageSize=25'

const roleChange: AuditLogEntry = {
  id: 'log-2',
  occurredAt: '2026-12-12T13:35:00Z',
  action: 'UserRoleChanged',
  actorId: admin.user.id,
  actorName: 'Ivo Ivić',
  actorEmail: 'admin@algebra.hr',
  targetId: student.user.id,
  targetName: 'Ana Anić',
  description: 'Promijenjena uloga korisnika: Student → Član studentske udruge.',
}

const failedLogin: AuditLogEntry = {
  id: 'log-1',
  occurredAt: '2026-12-12T09:10:00Z',
  action: 'LoginFailed',
  actorId: null,
  actorName: 'Nepoznat korisnik',
  actorEmail: 'nepoznat@algebra.hr',
  targetId: null,
  targetName: null,
  description: 'Neuspješna prijava – ne postoji račun s ovom e-mail adresom.',
}

function page(items: AuditLogEntry[], totalCount = items.length, pageNumber = 1) {
  return { items, totalCount, page: pageNumber, pageSize: 25 }
}

const baseHandlers = {
  'GET /api/users/me': () => json(200, auditAdmin),
  'GET /api/users': () => json(200, { users: [admin.user, student.user] }),
}

describe('Audit log (SCRUM-549)', () => {
  it('shows who did what in plain language', async () => {
    signInBeforeRender()
    mockApi({
      ...baseHandlers,
      [`GET /api/audit-logs?${firstPage}`]: () => json(200, page([roleChange, failedLogin])),
    })
    renderApp('/audit-log')

    expect(await screen.findByRole('heading', { name: 'Aktivnosti (2)' })).toBeInTheDocument()
    const [, firstRow, secondRow] = screen.getAllByRole('row')

    expect(within(firstRow).getByText('Promjena uloge')).toBeInTheDocument()
    expect(within(firstRow).getByRole('button', { name: 'Ivo Ivić' })).toBeInTheDocument()
    expect(firstRow).toHaveTextContent('Promijenjena uloga korisnika: Student → Član studentske udruge.')
    expect(firstRow).toHaveTextContent('Odnosi se na: Ana Anić')

    expect(within(secondRow).getByText('Neuspješna prijava')).toBeInTheDocument()
    expect(secondRow).toHaveTextContent('Nepoznat korisnik')
    expect(secondRow).toHaveTextContent('nepoznat@algebra.hr')
    // Developer details stay out of the table.
    expect(screen.queryByText('UserRoleChanged')).not.toBeInTheDocument()
    expect(screen.queryByText(admin.user.id)).not.toBeInTheDocument()
  })

  it('filters by user and activity', async () => {
    signInBeforeRender()
    const filtered = `userId=${student.user.id}&action=UserRoleChanged&${firstPage}`
    const calls = mockApi({
      ...baseHandlers,
      [`GET /api/audit-logs?${firstPage}`]: () => json(200, page([roleChange, failedLogin])),
      [`GET /api/audit-logs?${filtered}`]: () => json(200, page([roleChange])),
    })
    renderApp('/audit-log')
    const user = userEvent.setup()

    await screen.findByRole('heading', { name: 'Aktivnosti (2)' })
    await user.selectOptions(screen.getByLabelText('Korisnik'), 'Ana Anić (ana@algebra.hr)')
    await user.selectOptions(screen.getByLabelText('Aktivnost'), 'Promjena uloge')
    await user.click(screen.getByRole('button', { name: 'Primijeni filtre' }))

    expect(await screen.findByRole('heading', { name: 'Aktivnosti (1)' })).toBeInTheDocument()
    expect(calls.map((c) => c.path)).toContain(`/api/audit-logs?${filtered}`)
  })

  it('clicking a name shows only that user', async () => {
    signInBeforeRender()
    const calls = mockApi({
      ...baseHandlers,
      [`GET /api/audit-logs?${firstPage}`]: () => json(200, page([roleChange])),
      [`GET /api/audit-logs?userId=${student.user.id}&${firstPage}`]: () => json(200, page([])),
    })
    renderApp('/audit-log')

    await userEvent.setup().click(await screen.findByRole('button', { name: 'Ana Anić' }))

    expect(await screen.findByText('Nema aktivnosti koje odgovaraju odabranim filtrima.')).toBeInTheDocument()
    expect(screen.getByLabelText('Korisnik')).toHaveValue(student.user.id)
    expect(calls.at(-1)?.path).toBe(`/api/audit-logs?userId=${student.user.id}&${firstPage}`)
  })

  it('does not send a period that ends before it starts', async () => {
    signInBeforeRender()
    const calls = mockApi({
      ...baseHandlers,
      [`GET /api/audit-logs?${firstPage}`]: () => json(200, page([])),
    })
    renderApp('/audit-log')
    const user = userEvent.setup()

    await screen.findByText('Još nema zabilježenih aktivnosti.')
    await user.type(screen.getByLabelText('Od'), '2026-12-12')
    await user.type(screen.getByLabelText('Do'), '2026-12-10')
    await user.click(screen.getByRole('button', { name: 'Primijeni filtre' }))

    expect(screen.getByText('Datum „Do” ne može biti prije datuma „Od”.')).toBeInTheDocument()
    expect(calls.filter((c) => c.path.startsWith('/api/audit-logs'))).toHaveLength(1)
  })

  it('pages through the log', async () => {
    signInBeforeRender()
    mockApi({
      ...baseHandlers,
      [`GET /api/audit-logs?${firstPage}`]: () => json(200, page([roleChange], 30)),
      'GET /api/audit-logs?page=2&pageSize=25': () => json(200, page([failedLogin], 30, 2)),
    })
    renderApp('/audit-log')
    const user = userEvent.setup()

    expect(await screen.findByText('Prikazano 1–1 od 30')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Prethodna' })).toBeDisabled()
    await user.click(screen.getByRole('button', { name: 'Sljedeća' }))

    expect(await screen.findByText('Prikazano 26–26 od 30')).toBeInTheDocument()
    expect(screen.getByText('Stranica 2 / 2')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Sljedeća' })).toBeDisabled()
  })

  it('shows the API error', async () => {
    signInBeforeRender()
    mockApi({
      ...baseHandlers,
      [`GET /api/audit-logs?${firstPage}`]: () =>
        problem(500, 'Server.Error', 'Došlo je do pogreške. Pokušajte ponovno.'),
    })
    renderApp('/audit-log')

    expect(await screen.findByRole('alert')).toHaveTextContent('Došlo je do pogreške. Pokušajte ponovno.')
  })

  it('is linked in the header only for users who may see it', async () => {
    signInBeforeRender()
    mockApi({ 'GET /api/users/me': () => json(200, auditAdmin) })
    renderApp('/')

    expect(await screen.findByRole('link', { name: 'Zapisnik aktivnosti' })).toBeInTheDocument()
  })

  it('sends users without the permission back to the home page', async () => {
    signInBeforeRender()
    mockApi({ 'GET /api/users/me': () => json(200, student) })
    renderApp('/audit-log')

    expect(await screen.findByText('Prijavljeni ste kao Ana Anić (Student).')).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Zapisnik aktivnosti' })).not.toBeInTheDocument()
  })
})

describe('Audit log query string', () => {
  it('turns the chosen days into a period in the local time zone, including the last day', () => {
    const query = new URLSearchParams(
      toQueryString(
        {
          userId: '',
          action: '',
          fromDate: '2026-12-10',
          toDate: '2026-12-12',
        },
        1,
      ),
    )

    expect(new Date(query.get('from')!)).toEqual(new Date(2026, 11, 10))
    expect(new Date(query.get('to')!)).toEqual(new Date(2026, 11, 13))
  })
})
