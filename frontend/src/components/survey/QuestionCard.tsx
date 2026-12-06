import type { Ref } from 'react'
import type { QuestionType } from '../../api/surveys'
import type { QuestionDraft, QuestionTypeDefinition } from '../../surveys/questionTypes'
import type { QuestionErrors } from '../../surveys/surveyDraft'
import { surveyRules } from '../../surveys/surveyRules'

interface QuestionCardProps {
  question: QuestionDraft
  number: number
  total: number
  /** Definition of this question's type – the card never looks at the type itself. */
  definition: QuestionTypeDefinition
  typeOptions: QuestionTypeDefinition[]
  errors?: QuestionErrors
  canDuplicate: boolean
  textInputRef?: Ref<HTMLTextAreaElement>
  onChange: (patch: Partial<QuestionDraft>) => void
  onChangeType: (type: QuestionType) => void
  onMove: (offset: -1 | 1) => void
  onDuplicate: () => void
  onRemove: () => void
}

// SOLID – D (Dependency Inversion): kartica ne uvozi ChoiceOptionsEditor ni RatingScaleEditor.
// Ovisi samo o apstrakciji QuestionTypeDefinition koju dobije kroz props i od nje traži editor
// postavki – zato novi tip pitanja ne traži nikakvu izmjenu kartice.
// SOLID – S (Single Responsibility): kartica prikazuje jedno pitanje i javlja što je korisnik
// napravio; sama ne mijenja popis pitanja ni ne provjerava pravila.
export function QuestionCard({
  question,
  number,
  total,
  definition,
  typeOptions,
  errors,
  canDuplicate,
  textInputRef,
  onChange,
  onChangeType,
  onMove,
  onDuplicate,
  onRemove,
}: QuestionCardProps) {
  const id = `question-${question.key}`
  const textErrorId = errors?.text ? `${id}-text-error` : undefined
  const settingsErrorId = errors?.settings ? `${id}-settings-error` : undefined

  return (
    <section className="card survey-q" aria-labelledby={`${id}-title`}>
      <div className="survey-row sb wrap">
        <h3 id={`${id}-title`} className="survey-qh">
          Pitanje {number}
        </h3>
        <div className="survey-row wrap">
          <button type="button" className="survey-ib" aria-label={`Pomakni pitanje ${number} gore`} disabled={number === 1} onClick={() => onMove(-1)}>
            ↑
          </button>
          <button type="button" className="survey-ib" aria-label={`Pomakni pitanje ${number} dolje`} disabled={number === total} onClick={() => onMove(1)}>
            ↓
          </button>
          <button type="button" className="survey-ib" disabled={!canDuplicate} onClick={onDuplicate}>
            Dupliraj
          </button>
          <button type="button" className="survey-ib del" onClick={onRemove}>
            Obriši
          </button>
        </div>
      </div>

      <div className="survey-grid">
        <div className="col survey-grow">
          <label className="lbl" htmlFor={`${id}-text`}>
            Tekst pitanja
          </label>
          <textarea
            id={`${id}-text`}
            ref={textInputRef}
            rows={2}
            className={errors?.text ? 'inp survey-ta bad' : 'inp survey-ta'}
            aria-invalid={errors?.text ? true : undefined}
            aria-describedby={textErrorId}
            maxLength={surveyRules.questionTextMaxLength}
            value={question.text}
            onChange={(event) => onChange({ text: event.target.value })}
          />
          {errors?.text && (
            <p id={textErrorId} className="errt">
              {errors.text}
            </p>
          )}
        </div>
        <div className="col">
          <label className="lbl" htmlFor={`${id}-type`}>
            Tip pitanja
          </label>
          <select
            id={`${id}-type`}
            className="inp"
            value={question.type}
            onChange={(event) => onChangeType(event.target.value as QuestionType)}
          >
            {typeOptions.map((option) => (
              <option key={option.type} value={option.type}>
                {option.label}
              </option>
            ))}
          </select>
        </div>
      </div>

      {definition.renderSettings(question, onChange, settingsErrorId ?? null)}
      {errors?.settings && (
        <p id={settingsErrorId} className="errt">
          {errors.settings}
        </p>
      )}

      <label className="survey-chk">
        <input type="checkbox" checked={question.isRequired} onChange={(event) => onChange({ isRequired: event.target.checked })} />
        Obavezno pitanje
      </label>
    </section>
  )
}
