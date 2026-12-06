import { surveyRules } from '../../surveys/surveyRules'

interface RatingScaleEditorProps {
  idPrefix: string
  value: number
  onChange: (scaleMax: number) => void
}

// SOLID – S (Single Responsibility): komponenta samo bira skalu ocjene (1–5, 1–7 ili 1–10).
// SOLID – I (Interface Segregation): dobiva samo vrijednost skale – ništa o opcijama ni tekstu pitanja.
export function RatingScaleEditor({ idPrefix, value, onChange }: RatingScaleEditorProps) {
  return (
    <fieldset className="survey-fieldset col">
      <legend className="lbl">Skala od 1 do</legend>
      <div className="survey-row wrap">
        {surveyRules.ratingScales.map((scale) => (
          <label key={scale} className="survey-chk">
            <input
              type="radio"
              name={`${idPrefix}-scale`}
              value={scale}
              checked={value === scale}
              onChange={() => onChange(scale)}
            />
            {scale}
          </label>
        ))}
      </div>
    </fieldset>
  )
}
