import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../api/client'
import type { SurveyResponse } from '../api/surveys'
import { createSurveyEditor } from '../surveys/surveyEditor'
import type { SurveyDraft } from '../surveys/surveyDraft'
import { json, mockApi, problem } from './testUtils'

const authorizedRequest = <T,>(call: (token: string) => Promise<T>) => call('access-1')
const editor = createSurveyEditor(authorizedRequest)

const survey: SurveyResponse = {
  id: 's1',
  title: 'Izbori',
  description: null,
  status: 'Template',
  organizerId: 'u1',
  createdAt: '2026-12-01T10:00:00Z',
  updatedAt: null,
  questions: [
    { id: 'q2', order: 2, text: 'Ocjena', type: 'Rating', isRequired: true, options: [], scaleMax: 5 },
    { id: 'q1', order: 1, text: 'Koga?', type: 'SingleChoice', isRequired: true, options: ['A', 'B'], scaleMax: null },
  ],
}

const draft = (title = 'Izbori'): SurveyDraft => ({
  title,
  description: '',
  questions: [{ key: 'k1', text: 'Komentar', type: 'Text', isRequired: false, options: [], scaleMax: null }],
})

afterEach(() => vi.unstubAllGlobals())

describe('surveyEditor facade', () => {
  it('loads a survey as an editable form draft with questions in order', async () => {
    mockApi({ 'GET /api/surveys/s1': () => json(200, survey) })

    const loaded = await editor.loadForEdit('s1')

    expect(loaded.editable).toBe(true)
    expect(loaded.draft.description).toBe('')
    expect(loaded.draft.questions.map((q) => q.text)).toEqual(['Koga?', 'Ocjena'])
    expect(new Set(loaded.draft.questions.map((q) => q.key)).size).toBe(2)
  })

  it('marks an active survey as not editable', async () => {
    mockApi({ 'GET /api/surveys/s1': () => json(200, { ...survey, status: 'Active' }) })

    expect((await editor.loadForEdit('s1')).editable).toBe(false)
  })

  it('does not call the API when the form is invalid', async () => {
    const calls = mockApi({})

    const result = await editor.save(draft(''), 'Draft', 's1')

    expect(result).toMatchObject({ ok: false, message: 'Provjerite označena polja.', errors: { title: 'Unesite naslov ankete.' } })
    expect(calls).toHaveLength(0)
  })

  it('creates without an id and updates with an id', async () => {
    const calls = mockApi({
      'POST /api/surveys': () => json(201, survey),
      'PUT /api/surveys/s1': () => json(200, survey),
    })

    await editor.save(draft(), 'Draft')
    await editor.save(draft(), 'Template', 's1')

    expect(calls.map((c) => `${c.method} ${c.path}`)).toEqual(['POST /api/surveys', 'PUT /api/surveys/s1'])
    expect(calls[1].body).toMatchObject({ title: 'Izbori', description: null, status: 'Template' })
  })

  it('turns a business error into a form message', async () => {
    mockApi({ 'PUT /api/surveys/s1': () => problem(409, 'Survey.NotEditable', 'Objavljena anketa se ne može mijenjati.') })

    const result = await editor.save(draft(), 'Draft', 's1')

    expect(result).toEqual({ ok: false, errors: { byQuestion: {} }, message: 'Objavljena anketa se ne može mijenjati.' })
  })

  it('maps server field errors onto questions', async () => {
    mockApi({
      'PUT /api/surveys/s1': () =>
        json(400, { status: 400, title: 'Validation', errors: { 'questions[0].Text': ['Predugo.'] } }),
    })

    const result = await editor.save(draft(), 'Draft', 's1')

    expect(result).toMatchObject({ ok: false, errors: { byQuestion: { k1: { text: 'Predugo.' } } } })
  })

  it('duplicates and lists through the API', async () => {
    const calls = mockApi({
      'POST /api/surveys/s1/duplicate': () => json(201, { ...survey, id: 's2', status: 'Draft' }),
      'GET /api/surveys/mine': () => json(200, { surveys: [] }),
    })

    expect((await editor.duplicate('s1')).id).toBe('s2')
    expect(await editor.listMine()).toEqual([])
    expect(calls[0].authorization).toBe('Bearer access-1')
  })

  it('reports an unreachable server as a form message', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => Promise.reject(new TypeError('Failed to fetch'))))

    const result = await editor.save(draft(), 'Draft')

    expect(result).toMatchObject({ ok: false, message: 'Poslužitelj nije dostupan. Provjerite vezu i pokušajte ponovno.' })
  })

  it('rethrows errors that do not come from the API', async () => {
    const failing = createSurveyEditor(() => Promise.reject(new Error('boom')))

    await expect(failing.save(draft(), 'Draft')).rejects.toThrow('boom')
    await expect(failing.save(draft(), 'Draft')).rejects.not.toBeInstanceOf(ApiError)
  })
})
