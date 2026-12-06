import { surveyRules } from '../../surveys/surveyRules'

interface RatingScaleEditorProps {
  idPrefix: string
  value: number
  onChange: (scaleMax: number) => void
}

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
