import { describe, expect, it } from 'vitest'
import type { QuestionType } from '../api/surveys'
import { questionTypeList, questionTypes, type QuestionDraft, type QuestionTypeDefinition } from '../surveys/questionTypes'
import {
  addQuestion,
  changeQuestionType,
  duplicateQuestion,
  emptySurvey,
  fromServerErrors,
  hasErrors,
  moveQuestion,
  newQuestion,
  noQuestionsMessage,
  removeQuestion,
  toCreateRequest,
  validateSurvey,
} from '../surveys/surveyDraft'
import { surveyRules } from '../surveys/surveyRules'

const question = (type: QuestionType, patch: Partial<QuestionDraft> = {}): QuestionDraft => ({
  ...newQuestion(type),
  text: 'Pitanje',
  ...patch,
})

describe('surveyDraft (SCRUM-574)', () => {
  it('adds questions up to the maximum of 20 and no more', () => {
    let questions: QuestionDraft[] = []
    for (let i = 0; i < surveyRules.maxQuestions + 3; i++) questions = addQuestion(questions, 'Text')

    expect(questions).toHaveLength(surveyRules.maxQuestions)
    expect(duplicateQuestion(questions, 0)).toBe(questions)
  })

  it('duplicates a question right after the original with a new key and its own options', () => {
    const original = question('SingleChoice', { options: ['A', 'B'] })

    const [, copy] = duplicateQuestion([original], 0)
    copy.options.push('C')

    expect(copy.key).not.toBe(original.key)
    expect(original.options).toEqual(['A', 'B'])
  })

  it('moves questions and ignores moves past the ends', () => {
    const [a, b] = [question('Text'), question('Rating')]

    expect(moveQuestion([a, b], 1, -1)).toEqual([b, a])
    expect(moveQuestion([a, b], 0, -1)).toEqual([a, b])
    expect(moveQuestion([a, b], 1, 1)).toEqual([a, b])
    expect(removeQuestion([a, b], 0)).toEqual([b])
  })

  it('keeps the typed options when switching between the two choice types', () => {
    const single = question('SingleChoice', { options: ['Da', 'Ne'] })

    expect(changeQuestionType(single, 'MultipleChoice').options).toEqual(['Da', 'Ne'])
    expect(changeQuestionType(single, 'Rating')).toMatchObject({ options: [], scaleMax: 5 })
    expect(changeQuestionType(single, 'Text')).toMatchObject({ options: [], scaleMax: null })
  })

  it('requires questions only when publishing', () => {
    const draft = { ...emptySurvey(), title: 'Anketa' }

    expect(validateSurvey(draft, 'Active').questions).toBe(noQuestionsMessage)
    expect(hasErrors(validateSurvey(draft, 'Draft'))).toBe(false)
    expect(hasErrors(validateSurvey(draft, 'Template'))).toBe(false)
  })

  it('reports title, question text and settings errors per question', () => {
    const choice = question('SingleChoice', { options: ['A', 'a'] })
    const empty = question('Text', { text: '  ' })

    const errors = validateSurvey({ title: ' ', description: '', questions: [choice, empty] }, 'Draft')

    expect(errors.title).toBe('Unesite naslov ankete.')
    expect(errors.byQuestion[choice.key]).toEqual({ settings: 'Opcije se ne smiju ponavljati.' })
    expect(errors.byQuestion[empty.key]).toEqual({ text: 'Unesite tekst pitanja.' })
  })

  it('builds a trimmed request with a null description when it is blank', () => {
    const choice = question('SingleChoice', { text: ' Koga? ', options: [' A ', 'B'] })

    expect(toCreateRequest({ title: ' Izbori ', description: '   ', questions: [choice] }, 'Active')).toEqual({
      title: 'Izbori',
      description: null,
      status: 'Active',
      questions: [{ text: 'Koga?', type: 'SingleChoice', isRequired: true, options: ['A', 'B'], scaleMax: null }],
    })
  })

  it('maps server validation errors onto the right fields and questions', () => {
    const [first, second] = [question('Text'), question('Rating')]

    const errors = fromServerErrors(
      {
        title: ['Predug naslov.'],
        questions: ['Previše pitanja.'],
        'questions[0].Text': ['Prazan tekst.'],
        'questions[1].ScaleMax': ['Kriva skala.'],
        'questions[9].Text': ['Nepostojeće pitanje.'],
      },
      [first, second],
    )

    expect(errors).toEqual({
      title: 'Predug naslov.',
      questions: 'Previše pitanja.',
      byQuestion: { [first.key]: { text: 'Prazan tekst.' }, [second.key]: { settings: 'Kriva skala.' } },
    })
  })

  // SOLID – L (Liskov Substitution) – dokaz testom: svaka definicija tipa poštuje isti ugovor –
  // validateSettings nikad ne baca iznimku i vraća string ili null, a initialSettings daje ispravan
  // početni oblik. Novi tip koji to prekrši pada ovdje.
  describe.each(questionTypeList)('definition $label', (definition) => {
    const awkward: Partial<QuestionDraft>[] = [
      { options: [] },
      { options: ['', ' '] },
      { options: ['a', 'A'] },
      { options: Array(surveyRules.maxChoiceOptions + 1).fill('x') },
      { scaleMax: null },
      { scaleMax: 4 },
      { options: ['a', 'b'], scaleMax: 10 },
    ]

    it('never throws and returns a message or null', () => {
      for (const patch of awkward) {
        const result = definition.validateSettings(question(definition.type, patch))
        expect(result === null || typeof result === 'string').toBe(true)
      }
    })

    it('starts with settings that are already valid apart from empty choice options', () => {
      const fresh = { ...question(definition.type), options: newQuestion(definition.type).options.map((_, i) => `O${i}`) }
      expect(definition.validateSettings(fresh)).toBeNull()
    })
  })

  // SOLID – D (Dependency Inversion) – dokaz testom: validateSurvey dobiva definicije tipova kao
  // parametar, pa mu podmećemo lažnu definiciju i on prenosi točno njezinu poruku.
  it('validateSurvey reports whatever the injected definition returns', () => {
    const fake: QuestionTypeDefinition = { ...questionTypes.Text, validateSettings: () => 'Lažno pravilo kaže ne.' }
    const definitions = { ...questionTypes, Text: fake }
    const text = question('Text')

    const errors = validateSurvey({ title: 'Anketa', description: '', questions: [text] }, 'Active', definitions)

    expect(errors.byQuestion[text.key]).toEqual({ settings: 'Lažno pravilo kaže ne.' })
  })
})
