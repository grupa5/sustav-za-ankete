import { useEffect, useMemo, useRef, useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { ApiError } from '../api/client'
import type { QuestionType, SurveyStatus } from '../api/surveys'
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
  moveQuestion,
  removeQuestion,
  type SurveyDraft,
  type SurveyFormErrors,
} from '../surveys/surveyDraft'
import { createSurveyEditor } from '../surveys/surveyEditor'
import { surveyRules } from '../surveys/surveyRules'

const noErrors: SurveyFormErrors = { byQuestion: {} }

const createdMessages: Record<SurveyStatus, (title: string) => string> = {
  Draft: (title) => `Anketa „${title}” spremljena je kao draft. Možete je objaviti kasnije.`,
  Template: (title) => `Anketa „${title}” spremljena je kao predložak.`,
  Active: (title) => `Anketa „${title}” je objavljena.`,
}

const updatedMessages: Record<SurveyStatus, (title: string) => string> = {
  Draft: (title) => `Promjene na anketi „${title}” spremljene su kao draft.`,
  Template: (title) => `Promjene na anketi „${title}” spremljene su kao predložak.`,
  Active: (title) => `Anketa „${title}” je objavljena.`,
}

type LoadState = { status: 'loading' } | { status: 'error'; message: string } | { status: 'locked' } | { status: 'ready' }

export interface NoticeState {
  notice?: string
}

export function SurveyFormPage({ surveyId }: { surveyId?: string }) {
  const { authorizedRequest } = useAuth()
  const editor = useMemo(() => createSurveyEditor(authorizedRequest), [authorizedRequest])
  const navigate = useNavigate()
  const location = useLocation()
  const formRef = useRef<HTMLFormElement>(null)
  const savedRef = useRef<HTMLDivElement>(null)
  const [load, setLoad] = useState<LoadState>(surveyId ? { status: 'loading' } : { status: 'ready' })
  const [draft, setDraft] = useState<SurveyDraft>(emptySurvey)
  const [errors, setErrors] = useState<SurveyFormErrors>(noErrors)
  const [formError, setFormError] = useState<string | null>(null)
  const [savedMessage, setSavedMessage] = useState<string | null>((location.state as NoticeState | null)?.notice ?? null)
  const [submitting, setSubmitting] = useState<SurveyStatus | null>(null)
  const [failedSubmits, setFailedSubmits] = useState(0)
  const [focusQuestionKey, setFocusQuestionKey] = useState<string | null>(null)

  useEffect(() => {
    if (!surveyId) return
    let active = true
    editor
      .loadForEdit(surveyId)
      .then((survey) => {
        if (!active) return
        setDraft(survey.draft)
        setLoad(survey.editable ? { status: 'ready' } : { status: 'locked' })
      })
      .catch((error: unknown) => {
        if (!active) return
        setLoad({ status: 'error', message: error instanceof ApiError ? error.message : 'Anketu nije moguće učitati.' })
      })
    return () => {
      active = false
    }
  }, [editor, surveyId])

  useEffect(() => {
    if (failedSubmits === 0) return
    formRef.current?.querySelector<HTMLElement>('[aria-invalid="true"], .survey-focus')?.focus()
  }, [failedSubmits])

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
    setSubmitting(status)

    try {
      const result = await editor.save(draft, status, surveyId)
      if (!result.ok) {
        setErrors(result.errors)
        setFormError(result.message)
        setFailedSubmits((count) => count + 1)
        return
      }

      const { survey } = result
      setErrors(noErrors)
      if (surveyId) {
        navigate('/surveys', { state: { notice: updatedMessages[survey.status](survey.title) } satisfies NoticeState })
      } else {
        setDraft(emptySurvey())
        setSavedMessage(createdMessages[survey.status](survey.title))
      }
    } finally {
      setSubmitting(null)
    }
  }

  const heading = surveyId ? 'Uredi anketu' : 'Nova anketa'

  return (
    <>
      <Header />
      <main className="w880">
        <div className="head">
          <h1>{heading}</h1>
          <p className="muted">
            {surveyId
              ? 'Uređivati se mogu nacrti i predlošci. Promjene spremite kao draft ili predložak, ili anketu odmah objavite.'
              : 'Unesite osnovne podatke i pitanja. Anketu možete spremiti kao draft ili predložak i objaviti je kasnije.'}
          </p>
        </div>

        {savedMessage && (
          <div ref={savedRef} tabIndex={-1}>
            <Alert kind="info">{savedMessage}</Alert>
          </div>
        )}

        {load.status === 'loading' && (
          <p className="muted" aria-busy="true">
            Učitavanje ankete…
          </p>
        )}
        {load.status === 'error' && <Alert kind="error">{load.message}</Alert>}
        {load.status === 'locked' && (
          <Alert kind="error">Objavljena anketa se ne može uređivati. Na popisu anketa možete je duplicirati.</Alert>
        )}

        {load.status === 'ready' && (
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
        )}
      </main>
    </>
  )
}
