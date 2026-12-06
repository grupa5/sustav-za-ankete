import type { FieldErrors } from '../api/client'
import type { CreateSurveyRequest, QuestionType, SurveyStatus } from '../api/surveys'
import { questionTypes, type QuestionDraft, type QuestionTypeDefinition } from './questionTypes'
import { surveyRules } from './surveyRules'

// SOLID – S (Single Responsibility): ovdje je samo logika obrasca ankete – rad s popisom pitanja,
// provjera i pretvorba u zahtjev za API. Nema JSX-a ni poziva API-ja, pa se može testirati bez
// renderiranja stranice, a stranica (CreateSurveyPage) se bavi samo prikazom i događajima.

export interface SurveyDraft {
  title: string
  description: string
  questions: QuestionDraft[]
}

export interface QuestionErrors {
  text?: string
  settings?: string
}

export interface SurveyFormErrors {
  title?: string
  description?: string
  questions?: string
  /** Keyed by QuestionDraft.key. */
  byQuestion: Record<string, QuestionErrors>
}

type Definitions = Record<QuestionType, QuestionTypeDefinition>

export const noQuestionsMessage = 'Anketa mora sadržavati najmanje 1 pitanje.'

let lastKey = 0
const nextKey = () => `q${++lastKey}`

export const emptySurvey = (): SurveyDraft => ({ title: '', description: '', questions: [] })

export function newQuestion(type: QuestionType, definitions: Definitions = questionTypes): QuestionDraft {
  return { key: nextKey(), text: '', type, isRequired: true, ...definitions[type].initialSettings() }
}

export const canAddQuestion = (questions: QuestionDraft[]) => questions.length < surveyRules.maxQuestions

export function addQuestion(questions: QuestionDraft[], type: QuestionType): QuestionDraft[] {
  return canAddQuestion(questions) ? [...questions, newQuestion(type)] : questions
}

export function duplicateQuestion(questions: QuestionDraft[], index: number): QuestionDraft[] {
  if (!canAddQuestion(questions)) return questions
  const copy = { ...questions[index], key: nextKey(), options: [...questions[index].options] }
  return [...questions.slice(0, index + 1), copy, ...questions.slice(index + 1)]
}

export function moveQuestion(questions: QuestionDraft[], index: number, offset: -1 | 1): QuestionDraft[] {
  const target = index + offset
  if (target < 0 || target >= questions.length) return questions
  const moved = [...questions]
  ;[moved[index], moved[target]] = [moved[target], moved[index]]
  return moved
}

export function removeQuestion(questions: QuestionDraft[], index: number): QuestionDraft[] {
  return questions.filter((_, i) => i !== index)
}

export function changeQuestionType(
  question: QuestionDraft,
  type: QuestionType,
  definitions: Definitions = questionTypes,
): QuestionDraft {
  return { ...question, type, ...definitions[type].initialSettings(question) }
}

// SOLID – D (Dependency Inversion): provjera ovisi o apstrakciji "definicije tipova" koju dobiva
// kao parametar (zadano: questionTypes). Ne zna za ChoiceOptionsEditor ni za pravila pojedinog
// tipa – u testu joj se može dati lažna definicija.
// SOLID – O (Open/Closed): nema switch-a po tipu – pravila postavki daje definicija tipa.
export function validateSurvey(
  draft: SurveyDraft,
  status: SurveyStatus,
  definitions: Definitions = questionTypes,
): SurveyFormErrors {
  const errors: SurveyFormErrors = { byQuestion: {} }

  const title = draft.title.trim()
  if (!title) errors.title = 'Unesite naslov ankete.'
  else if (title.length > surveyRules.titleMaxLength)
    errors.title = `Naslov može imati najviše ${surveyRules.titleMaxLength} znakova.`

  if (draft.description.trim().length > surveyRules.descriptionMaxLength)
    errors.description = `Opis može imati najviše ${surveyRules.descriptionMaxLength} znakova.`

  if (status === 'Active' && draft.questions.length === 0) errors.questions = noQuestionsMessage
  else if (draft.questions.length > surveyRules.maxQuestions)
    errors.questions = `Anketa može imati najviše ${surveyRules.maxQuestions} pitanja.`

  for (const question of draft.questions) {
    const questionErrors: QuestionErrors = {}
    const text = question.text.trim()
    if (!text) questionErrors.text = 'Unesite tekst pitanja.'
    else if (text.length > surveyRules.questionTextMaxLength)
      questionErrors.text = `Pitanje može imati najviše ${surveyRules.questionTextMaxLength} znakova.`

    const settingsError = definitions[question.type].validateSettings(question)
    if (settingsError) questionErrors.settings = settingsError

    if (questionErrors.text || questionErrors.settings) errors.byQuestion[question.key] = questionErrors
  }

  return errors
}

export function hasErrors(errors: SurveyFormErrors): boolean {
  return Boolean(errors.title || errors.description || errors.questions || Object.keys(errors.byQuestion).length)
}

export function toCreateRequest(draft: SurveyDraft, status: SurveyStatus): CreateSurveyRequest {
  const description = draft.description.trim()
  return {
    title: draft.title.trim(),
    description: description || null,
    status,
    questions: draft.questions.map((q) => ({
      text: q.text.trim(),
      type: q.type,
      isRequired: q.isRequired,
      options: q.options.map((o) => o.trim()),
      scaleMax: q.scaleMax,
    })),
  }
}

const questionErrorKey = /^questions\[(\d+)\]\.(\w+)$/

/** Maps API validation errors (e.g. "questions[2].ScaleMax") onto the form. */
export function fromServerErrors(fieldErrors: FieldErrors, questions: QuestionDraft[]): SurveyFormErrors {
  const errors: SurveyFormErrors = { byQuestion: {} }

  for (const [key, messages] of Object.entries(fieldErrors)) {
    const message = messages[0]
    const match = questionErrorKey.exec(key)

    if (key === 'title') errors.title = message
    else if (key === 'description') errors.description = message
    else if (key === 'questions') errors.questions = message
    else if (match && questions[Number(match[1])]) {
      const questionKey = questions[Number(match[1])].key
      const field = match[2].toLowerCase() === 'text' ? 'text' : 'settings'
      errors.byQuestion[questionKey] = { ...errors.byQuestion[questionKey], [field]: message }
    }
  }

  return errors
}
