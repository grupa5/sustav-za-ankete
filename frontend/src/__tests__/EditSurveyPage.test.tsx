import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import type { SurveyResponse } from '../api/surveys'
import { json, mockApi, problem, renderApp, signInBeforeRender } from './testUtils'

const member = {
  user: {
    id: '01a2275b-1111-7efa-b713-16a221c282bb',
    email: 'clan@algebra.hr',
    username: 'clan',
    firstName: 'Marko',
    lastName: 'Marić',
    jmbag: '0246813579',
    role: 'StudentAssociationMember',
    isActive: true,
    createdAt: '2026-11-29T12:00:00Z',
  },
  permissions: ['profile.edit-own', 'profile.view-own', 'surveys.view', 'surveys.create'],
}

const draftSurvey: SurveyResponse = {
  id: 'd1',
  title: 'Izbori',
  description: 'Opis',
  status: 'Draft',
  organizerId: member.user.id,
  createdAt: '2026-12-01T10:00:00Z',
  updatedAt: null,
  questions: [
    { id: 'q1', order: 1, text: 'Koga podržavate?', type: 'SingleChoice', isRequired: true, options: ['Ana', 'Ivo'], scaleMax: null },
  ],
}

const list = {
  surveys: [
    { id: 'd1', title: 'Izbori', status: 'Draft', questionCount: 1, createdAt: '2026-12-01T10:00:00Z', updatedAt: null },
    { id: 'a1', title: 'Anketa o menzi', status: 'Active', questionCount: 3, createdAt: '2026-12-02T10:00:00Z', updatedAt: null },
  ],
}

function open(path: string, handlers: Parameters<typeof mockApi>[0] = {}) {
  signInBeforeRender()
  const calls = mockApi({ 'GET /api/users/me': () => json(200, member), ...handlers })
  renderApp(path)
  return { calls, user: userEvent.setup() }
}

describe('My surveys and editing (SCRUM-523)', () => {
  it('lists own surveys and offers edit only for drafts and templates', async () => {
    open('/surveys', { 'GET /api/surveys/mine': () => json(200, list) })

    const rows = await screen.findAllByRole('row')
    expect(within(rows[1]).getByText('Nacrt')).toBeInTheDocument()
    expect(within(rows[1]).getByRole('link', { name: 'Uredi anketu Izbori' })).toHaveAttribute('href', '/surveys/d1/edit')
    expect(within(rows[2]).getByText('Objavljena')).toBeInTheDocument()
    expect(within(rows[2]).queryByRole('link', { name: /Uredi/ })).not.toBeInTheDocument()
    expect(within(rows[2]).getByRole('button', { name: 'Dupliciraj anketu Anketa o menzi' })).toBeEnabled()
  })

  it('duplicates a published survey and opens the copy for editing', async () => {
    const { calls, user } = open('/surveys', {
      'GET /api/surveys/mine': () => json(200, list),
      'POST /api/surveys/a1/duplicate': () => json(201, { ...draftSurvey, id: 'c1', title: 'Anketa o menzi (kopija)' }),
      'GET /api/surveys/c1': () => json(200, { ...draftSurvey, id: 'c1', title: 'Anketa o menzi (kopija)' }),
    })

    await user.click(await screen.findByRole('button', { name: 'Dupliciraj anketu Anketa o menzi' }))

    expect(await screen.findByRole('heading', { name: 'Uredi anketu' })).toBeInTheDocument()
    expect(screen.getByText('Napravljena je kopija ankete „Anketa o menzi”. Uredite je i spremite.')).toBeInTheDocument()
    expect(await screen.findByLabelText('Naslov ankete *')).toHaveValue('Anketa o menzi (kopija)')
    expect(calls.some((c) => c.method === 'POST' && c.path === '/api/surveys/a1/duplicate')).toBe(true)
  })

  it('loads a draft into the form, saves changes and returns to the list', async () => {
    const { calls, user } = open('/surveys/d1/edit', {
      'GET /api/surveys/d1': () => json(200, draftSurvey),
      'PUT /api/surveys/d1': (call) => json(200, { ...draftSurvey, ...(call.body as object), status: 'Template' }),
      'GET /api/surveys/mine': () => json(200, list),
    })

    const title = await screen.findByLabelText('Naslov ankete *')
    expect(title).toHaveValue('Izbori')
    const question = screen.getByRole('region', { name: 'Pitanje 1' })
    expect(within(question).getByLabelText('Opcija 1')).toHaveValue('Ana')

    await user.clear(title)
    await user.type(title, 'Izbori 2027')
    await user.click(screen.getByRole('button', { name: 'Spremi kao predložak' }))

    expect(await screen.findByRole('heading', { name: 'Moje ankete' })).toBeInTheDocument()
    expect(screen.getByText('Promjene na anketi „Izbori 2027” spremljene su kao predložak.')).toBeInTheDocument()
    const put = calls.find((c) => c.method === 'PUT')!
    expect(put.body).toEqual({
      title: 'Izbori 2027',
      description: 'Opis',
      status: 'Template',
      questions: [{ text: 'Koga podržavate?', type: 'SingleChoice', isRequired: true, options: ['Ana', 'Ivo'], scaleMax: null }],
    })
  })

  it('does not show the form for a published survey', async () => {
    open('/surveys/a1/edit', { 'GET /api/surveys/a1': () => json(200, { ...draftSurvey, id: 'a1', status: 'Active' }) })

    expect(
      await screen.findByText('Objavljena anketa se ne može uređivati. Na popisu anketa možete je duplicirati.'),
    ).toBeInTheDocument()
    expect(screen.queryByLabelText('Naslov ankete *')).not.toBeInTheDocument()
  })

  it("shows the server message for someone else's survey", async () => {
    open('/surveys/x1/edit', {
      'GET /api/surveys/x1': () => problem(403, 'Survey.NotOwner', 'Možete mijenjati samo ankete koje ste sami kreirali.'),
    })

    expect(await screen.findByText('Možete mijenjati samo ankete koje ste sami kreirali.')).toBeInTheDocument()
  })
})
