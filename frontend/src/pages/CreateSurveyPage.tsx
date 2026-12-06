import { useEffect, useRef, useState } from 'react'
import { ApiError } from '../api/client'
import { surveysApi, type QuestionType, type SurveyStatus } from '../api/surveys'
import { useAuth } from '../auth/useAuth'
import { Alert } from '../components/Alert'
import { Header } from '../components/Header'
import { QuestionCard } from '../components/survey/QuestionCard'
import { questionTypeList, questionTypes, type QuestionDraft } from '../surveys/questionTypes'
import {
  addQuestion,
  canAddQuestion,
  changeQuestionType,
  duplicateQuestion,
  emptySurvey,
  fromServerErrors,
  hasErrors,
  moveQuestion,
  removeQuestion,
  toCreateRequest,
  validateSurvey,
  type SurveyDraft,
  type SurveyFormErrors,
} from '../surveys/surveyDraft'
import { surveyRules } from '../surveys/surveyRules'

const noErrors: SurveyFormErrors = { byQuestion: {} }

const savedMessages: Record<SurveyStatus, (title: string) => string> = {
  Draft: (title) => `Anketa „${title}” spremljena je kao draft. Možete je objaviti kasnije.`,
  Template: (title) => `Anketa „${title}” spremljena je kao predložak.`,
  Active: (title) => `Anketa „${title}” je objavljena.`,
}

// SOLID – S (Single Responsibility): stranica samo drži stanje obrasca, prikazuje ga i reagira na
// klikove. Pravila i pretvorbu radi surveyDraft.ts, editore postavki daju definicije tipova
// (questionTypes.tsx), a poziv API-ja surveysApi.
// SOLID – O (Open/Closed): gumbi za dodavanje i izbornik tipova grade se iz popisa definicija –
// novi tip pitanja se ovdje pojavi sam, bez izmjene stranice.
export function CreateSurveyPage() {
  const { authorizedRequest } = useAuth()
  const formRef = useRef<HTMLFormElement>(null)
  const savedRef = useRef<HTMLDivElement>(null)
  const [draft, setDraft] = useState<SurveyDraft>(emptySurvey)
  const [errors, setErrors] = useState<SurveyFormErrors>(noErrors)
  const [formError, setFormError] = useState<string | null>(null)
  const [savedMessage, setSavedMessage] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState<SurveyStatus | null>(null)
  const [failedSubmits, setFailedSubmits] = useState(0)
  const [focusQuestionKey, setFocusQuestionKey] = useState<string | null>(null)

  // After a failed submit, move focus to the first invalid field (or the question list error).
  useEffect(() => {
    if (failedSubmits === 0) return
    formRef.current?.querySelector<HTMLElement>('[aria-invalid="true"], .survey-focus')?.focus()
  }, [failedSubmits])

  // A new or duplicated question gets focus so the organizer can type right away.
  useEffect(() => {
    if (!focusQuestionKey) return
    document.getElementById(`question-${focusQuestionKey}-text`)?.focus()
  }, [focusQuestionKey])

  useEffect(() => {
    if (savedMessage) savedRef.current?.focus()
  }, [savedMessage])

  const { questions } = draft
  const remaining = surveyRules.maxQuestions - questions.length

  function update(change: Partial<SurveyDraft>) {
    setDraft((current) => ({ ...current, ...change }))
    setSavedMessage(null)
  }

  function updateQuestions(next: QuestionDraft[], focusKey?: string) {
    update({ questions: next })
    if (focusKey) setFocusQuestionKey(focusKey)
  }

  function updateQuestion(index: number, patch: Partial<QuestionDraft>) {
    updateQuestions(questions.map((q, i) => (i === index ? { ...q, ...patch } : q)))
  }

  function handleAdd(type: QuestionType) {
    const next = addQuestion(questions, type)
    updateQuestions(next, next.at(-1)?.key)
  }

  function handleDuplicate(index: number) {
    const next = duplicateQuestion(questions, index)
    updateQuestions(next, next[index + 1]?.key)
  }

  async function submit(status: SurveyStatus) {
    setFormError(null)
    setSavedMessage(null)

    const clientErrors = validateSurvey(draft, status)
    setErrors(clientErrors)
    if (hasErrors(clientErrors)) {
      setFormError('Provjerite označena polja.')
      setFailedSubmits((count) => count + 1)
      return
    }

    setSubmitting(status)
    try {
      const created = await authorizedRequest((token) => surveysApi.create(token, toCreateRequest(draft, status)))
      setDraft(emptySurvey())
      setErrors(noErrors)
      setSavedMessage(savedMessages[created.status](created.title))
    } catch (error) {
      if (!(error instanceof ApiError)) throw error

      if (error.code === 'Survey.NoQuestions') {
        setErrors({ ...noErrors, questions: error.message })
        setFormError('Provjerite označena polja.')
      } else if (Object.keys(error.fieldErrors).length > 0) {
        setErrors(fromServerErrors(error.fieldErrors, questions))
        setFormError('Provjerite označena polja.')
      } else {
        setFormError(error.message)
      }
      setFailedSubmits((count) => count + 1)
    } finally {
      setSubmitting(null)
    }
  }

  return (
    <>
      <Header />
      <main className="w880">
        <div className="head">
          <h1>Nova anketa</h1>
          <p className="muted">
            Unesite osnovne podatke i pitanja. Anketu možete spremiti kao draft ili predložak i objaviti je kasnije.
          </p>
        </div>

        {savedMessage && (
          <div ref={savedRef} tabIndex={-1}>
            <Alert kind="info">{savedMessage}</Alert>
          </div>
        )}

        <form ref={formRef} className="col gap16" onSubmit={(event) => event.preventDefault()} noValidate>
          {formError && <Alert kind="error">{formError}</Alert>}

          <section className="card" aria-labelledby="basics-title">
            <h2 id="basics-title">Osnovni podaci</h2>

            <div className="col">
              <div className="survey-row sb">
                <label className="lbl" htmlFor="survey-title">
                  Naslov ankete *
                </label>
                <span className="sm muted">
                  {draft.title.length} / {surveyRules.titleMaxLength}
                </span>
              </div>
              <input
                id="survey-title"
                className={errors.title ? 'inp bad' : 'inp'}
                maxLength={surveyRules.titleMaxLength}
                aria-invalid={errors.title ? true : undefined}
                aria-describedby={errors.title ? 'survey-title-error' : undefined}
                value={draft.title}
                onChange={(event) => update({ title: event.target.value })}
              />
              {errors.title && (
                <p id="survey-title-error" className="errt">
                  {errors.title}
                </p>
              )}
            </div>

            <div className="col">
              <div className="survey-row sb">
                <label className="lbl" htmlFor="survey-description">
                  Opis
                </label>
                <span className="sm muted">
                  {draft.description.length} / {surveyRules.descriptionMaxLength}
                </span>
              </div>
              <textarea
                id="survey-description"
                rows={4}
                className={errors.description ? 'inp survey-ta bad' : 'inp survey-ta'}
                maxLength={surveyRules.descriptionMaxLength}
                aria-invalid={errors.description ? true : undefined}
                aria-describedby={errors.description ? 'survey-description-error' : undefined}
                value={draft.description}
                onChange={(event) => update({ description: event.target.value })}
              />
              {errors.description && (
                <p id="survey-description-error" className="errt">
                  {errors.description}
                </p>
              )}
            </div>
          </section>

          <section className="col gap16" aria-labelledby="questions-title">
            <div className="survey-row sb">
              <h2 id="questions-title">Pitanja</h2>
              <span className="sm muted">
                {questions.length} / {surveyRules.maxQuestions}
              </span>
            </div>

            {errors.questions && (
              <p className="err survey-focus" tabIndex={-1} role="alert">
                {errors.questions}
              </p>
            )}

            {questions.length === 0 && <p className="survey-empty">Još nema pitanja. Dodajte prvo pitanje ispod.</p>}

            {questions.map((question, index) => (
              <QuestionCard
                key={question.key}
                question={question}
                number={index + 1}
                total={questions.length}
                definition={questionTypes[question.type]}
                typeOptions={questionTypeList}
                errors={errors.byQuestion[question.key]}
                canDuplicate={canAddQuestion(questions)}
                onChange={(patch) => updateQuestion(index, patch)}
                onChangeType={(type) => updateQuestion(index, changeQuestionType(question, type))}
                onMove={(offset) => updateQuestions(moveQuestion(questions, index, offset))}
                onDuplicate={() => handleDuplicate(index)}
                onRemove={() => updateQuestions(removeQuestion(questions, index))}
              />
            ))}

            <div className="card survey-add">
              <div className="survey-row sb wrap">
                <h3 className="survey-qh">Dodaj pitanje</h3>
                <span className="sm muted">
                  {remaining > 0 ? `Možete dodati još ${remaining}` : `Dosegnut je maksimum od ${surveyRules.maxQuestions} pitanja`}
                </span>
              </div>
              <div className="survey-row wrap">
                {questionTypeList.map((definition) => (
                  <button
                    key={definition.type}
                    type="button"
                    className="btn btn-sm survey-btn-dash"
                    disabled={remaining <= 0}
                    onClick={() => handleAdd(definition.type)}
                  >
                    + {definition.label}
                  </button>
                ))}
              </div>
            </div>
          </section>

          <div className="survey-bar">
            <div>
              <button type="button" className="btn" disabled={submitting !== null} onClick={() => submit('Draft')}>
                {submitting === 'Draft' ? 'Spremanje…' : 'Spremi kao draft'}
              </button>
              <button type="button" className="btn" disabled={submitting !== null} onClick={() => submit('Template')}>
                {submitting === 'Template' ? 'Spremanje…' : 'Spremi kao predložak'}
              </button>
              <button type="button" className="btn btn-p" disabled={submitting !== null} onClick={() => submit('Active')}>
                {submitting === 'Active' ? 'Objavljivanje…' : 'Objavi anketu'}
              </button>
            </div>
          </div>
        </form>
      </main>
    </>
  )
}
