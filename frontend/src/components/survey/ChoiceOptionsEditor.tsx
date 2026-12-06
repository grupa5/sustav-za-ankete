import { surveyRules } from '../../surveys/surveyRules'

interface ChoiceOptionsEditorProps {
  options: string[]
  multiple: boolean
  /** Id of the error message shown by the question card, or null when the options are valid. */
  errorId: string | null
  onChange: (options: string[]) => void
}

// SOLID – S (Single Responsibility): komponenta samo uređuje popis opcija (dodaj, promijeni, obriši).
// SOLID – I (Interface Segregation): dobiva samo opcije i povratni poziv za njih – ne cijelo
// pitanje ni skalu, koje joj ne trebaju. Zato je ne treba mijenjati kad pitanje dobije novo polje.
export function ChoiceOptionsEditor({ options, multiple, errorId, onChange }: ChoiceOptionsEditorProps) {
  const canAdd = options.length < surveyRules.maxChoiceOptions
  const canRemove = options.length > surveyRules.minChoiceOptions

  function change(index: number, value: string) {
    onChange(options.map((option, i) => (i === index ? value : option)))
  }

  return (
    <fieldset className="survey-fieldset col">
      <legend className="lbl">Opcije</legend>
      {options.map((option, index) => (
        <div key={index} className="survey-row">
          <span className={multiple ? 'survey-marker sq' : 'survey-marker'} aria-hidden="true" />
          <input
            className={errorId && !option.trim() ? 'inp bad' : 'inp'}
            aria-label={`Opcija ${index + 1}`}
            aria-invalid={errorId ? true : undefined}
            aria-describedby={errorId ?? undefined}
            value={option}
            maxLength={surveyRules.optionTextMaxLength}
            onChange={(event) => change(index, event.target.value)}
          />
          <button
            type="button"
            className="survey-ib del"
            aria-label={`Obriši opciju ${index + 1}`}
            disabled={!canRemove}
            onClick={() => onChange(options.filter((_, i) => i !== index))}
          >
            ✕
          </button>
        </div>
      ))}
      <div>
        <button type="button" className="btn btn-sm survey-btn-dash" disabled={!canAdd} onClick={() => onChange([...options, ''])}>
          + Dodaj opciju
        </button>
      </div>
    </fieldset>
  )
}
