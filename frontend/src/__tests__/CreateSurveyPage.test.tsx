import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import type { CreateSurveyRequest } from '../api/surveys'
import { json, mockApi, problem, renderApp, signInBeforeRender, student } from './testUtils'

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

function created(body: CreateSurveyRequest) {
  return json(201, {
    id: '01a2275b-2222-7efa-b713-16a221c282cc',
    title: body.title,
    description: body.description,
    status: body.status,
    organizerId: member.user.id,
    createdAt: '2026-12-06T12:00:00Z',
    questions: [],
  })
}

async function openPage(handlers: Parameters<typeof mockApi>[0] = {}) {
  signInBeforeRender()
  const calls = mockApi({ 'GET /api/users/me': () => json(200, member), ...handlers })
  renderApp('/surveys/new')
  await screen.findByRole('heading', { name: 'Nova anketa' })
  return { calls, user: userEvent.setup() }
}

describe('Create survey (SCRUM-522)', () => {
  it('does not publish a survey without questions and says why', async () => {
    const { calls, user } = await openPage()

    await user.type(screen.getByLabelText('Naslov ankete *'), 'Izbori')
    await user.click(screen.getByRole('button', { name: 'Objavi anketu' }))

    const alerts = screen.getAllByRole('alert').map((a) => a.textContent)
    expect(alerts).toEqual(['Provjerite označena polja.', 'Anketa mora sadržavati najmanje 1 pitanje.'])
    expect(calls.some((c) => c.path === '/api/surveys')).toBe(false)
  })

  it('publishes a survey with a choice and a rating question and resets the form', async () => {
    const { calls, user } = await openPage({ 'POST /api/surveys': (call) => created(call.body as CreateSurveyRequest) })

    await user.type(screen.getByLabelText('Naslov ankete *'), 'Izbor predstavnika')
    await user.type(screen.getByLabelText('Opis'), 'Glasanje za Studentski zbor')

    await user.click(screen.getByRole('button', { name: '+ Jednostruki izbor' }))
    const first = screen.getByRole('region', { name: 'Pitanje 1' })
    expect(within(first).getByLabelText('Tekst pitanja')).toHaveFocus()
    await user.keyboard('Koga podržavate?')
    await user.type(within(first).getByLabelText('Opcija 1'), 'Ana')
    await user.type(within(first).getByLabelText('Opcija 2'), 'Ivo')

    await user.click(screen.getByRole('button', { name: '+ Ocjena' }))
    const second = screen.getByRole('region', { name: 'Pitanje 2' })
    await user.type(within(second).getByLabelText('Tekst pitanja'), 'Zadovoljstvo')
    await user.click(within(second).getByLabelText('7'))
    await user.click(within(second).getByLabelText('Obavezno pitanje'))

    await user.click(screen.getByRole('button', { name: 'Objavi anketu' }))

    expect(await screen.findByText('Anketa „Izbor predstavnika” je objavljena.')).toBeInTheDocument()
    const post = calls.find((c) => c.method === 'POST')!
    expect(post.authorization).toBe('Bearer access-1')
    expect(post.body).toEqual({
      title: 'Izbor predstavnika',
      description: 'Glasanje za Studentski zbor',
      status: 'Active',
      questions: [
        { text: 'Koga podržavate?', type: 'SingleChoice', isRequired: true, options: ['Ana', 'Ivo'], scaleMax: null },
        { text: 'Zadovoljstvo', type: 'Rating', isRequired: false, options: [], scaleMax: 7 },
      ],
    })
    expect(screen.getByLabelText('Naslov ankete *')).toHaveValue('')
    expect(screen.getByText('Još nema pitanja. Dodajte prvo pitanje ispod.')).toBeInTheDocument()
  })

  it('saves a draft without questions', async () => {
    const { calls, user } = await openPage({ 'POST /api/surveys': (call) => created(call.body as CreateSurveyRequest) })

    await user.type(screen.getByLabelText('Naslov ankete *'), 'Skica')
    await user.click(screen.getByRole('button', { name: 'Spremi kao draft' }))

    expect(
      await screen.findByText('Anketa „Skica” spremljena je kao draft. Možete je objaviti kasnije.'),
    ).toBeInTheDocument()
    expect((calls.at(-1)!.body as CreateSurveyRequest).questions).toEqual([])
  })

  it('marks invalid question fields and focuses the first one', async () => {
    const { user } = await openPage()

    await user.type(screen.getByLabelText('Naslov ankete *'), 'Izbori')
    await user.click(screen.getByRole('button', { name: '+ Višestruki izbor' }))
    await user.click(screen.getByRole('button', { name: 'Spremi kao predložak' }))

    const card = screen.getByRole('region', { name: 'Pitanje 1' })
    expect(within(card).getByText('Unesite tekst pitanja.')).toBeInTheDocument()
    expect(within(card).getByText('Popunite sve opcije ili obrišite prazne.')).toBeInTheDocument()
    expect(within(card).getByLabelText('Tekst pitanja')).toHaveFocus()
  })

  it('stops adding questions at 20', async () => {
    const { user } = await openPage()

    for (let i = 0; i < 20; i++) await user.click(screen.getByRole('button', { name: '+ Tekstualno' }))

    expect(screen.getByText('Dosegnut je maksimum od 20 pitanja')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: '+ Tekstualno' })).toBeDisabled()
    expect(screen.getAllByRole('region', { name: /^Pitanje \d+$/ })).toHaveLength(20)
  })

  it('shows server validation errors on the matching question', async () => {
    const { user } = await openPage({
      'POST /api/surveys': () =>
        json(400, {
          status: 400,
          title: 'Validation failed',
          code: 'Validation',
          errors: { 'questions[0].ScaleMax': ['Scale must be 5, 7 or 10.'] },
        }),
    })

    await user.type(screen.getByLabelText('Naslov ankete *'), 'Izbori')
    await user.click(screen.getByRole('button', { name: '+ Ocjena' }))
    await user.type(screen.getByLabelText('Tekst pitanja'), 'Ocjena')
    await user.click(screen.getByRole('button', { name: 'Objavi anketu' }))

    const card = screen.getByRole('region', { name: 'Pitanje 1' })
    expect(await within(card).findByText('Scale must be 5, 7 or 10.')).toBeInTheDocument()
    expect(screen.getByText('Provjerite označena polja.')).toBeInTheDocument()
  })

  it('shows the server rule Survey.NoQuestions on the question list', async () => {
    const { user } = await openPage({
      'POST /api/surveys': () => problem(400, 'Survey.NoQuestions', 'Anketa mora sadržavati najmanje 1 pitanje.'),
    })

    await user.type(screen.getByLabelText('Naslov ankete *'), 'Izbori')
    await user.click(screen.getByRole('button', { name: '+ Tekstualno' }))
    await user.type(screen.getByLabelText('Tekst pitanja'), 'Komentar')
    await user.click(screen.getByRole('button', { name: 'Objavi anketu' }))

    expect(await screen.findByText('Anketa mora sadržavati najmanje 1 pitanje.')).toHaveClass('survey-focus')
  })

  it('shows the API message when the server fails without field errors', async () => {
    const { user } = await openPage({
      'POST /api/surveys': () => problem(500, 'Server.Error', 'Došlo je do pogreške na poslužitelju.'),
    })

    await user.type(screen.getByLabelText('Naslov ankete *'), 'Izbori')
    await user.click(screen.getByRole('button', { name: 'Spremi kao draft' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Došlo je do pogreške na poslužitelju.')
    expect(screen.getByLabelText('Naslov ankete *')).toHaveValue('Izbori')
  })

  it('hides the link from students and sends them back to the home page', async () => {
    signInBeforeRender()
    mockApi({ 'GET /api/users/me': () => json(200, student) })
    renderApp('/surveys/new')

    expect(await screen.findByText('Prijavljeni ste kao Ana Anić (Student).')).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Nova anketa' })).not.toBeInTheDocument()
  })

  it('shows the Nova anketa link to association members', async () => {
    await openPage()

    expect(screen.getByRole('link', { name: 'Nova anketa' })).toBeInTheDocument()
  })
})
