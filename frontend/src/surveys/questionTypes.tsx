import type { ReactNode } from 'react'
import type { QuestionType } from '../api/surveys'
import { ChoiceOptionsEditor } from '../components/survey/ChoiceOptionsEditor'
import { RatingScaleEditor } from '../components/survey/RatingScaleEditor'
import { surveyRules } from './surveyRules'

/** A question while it is being edited in the form (`key` only identifies it in React). */
export interface QuestionDraft {
  key: string
  text: string
  type: QuestionType
  isRequired: boolean
  options: string[]
  scaleMax: number | null
}

type Settings = Pick<QuestionDraft, 'options' | 'scaleMax'>

// SOLID – I (Interface Segregation): definicija tipa sadrži samo ono što forma za KREIRANJE
// treba (naziv, početne postavke, provjera, editor postavki). Prikaz za glasanje i rezultati
// nisu ovdje – dobit će svoja mala sučelja kad dođu te priče.
//
// SOLID – L (Liskov Substitution) – ugovor koji poštuje svaka definicija:
//   * validateSettings vraća poruku ili null i NIKAD ne baca iznimku;
//   * renderSettings vraća editor ili null (tip bez postavki) – nikad ne baca iznimku;
//     poruku greške prikazuje kartica pitanja, editor samo označi polja (errorId);
//   * initialSettings uvijek vraća ispravan početni oblik za taj tip.
// Zato stranica i QuestionCard rade s bilo kojim tipom na isti način.
export interface QuestionTypeDefinition {
  type: QuestionType
  label: string
  initialSettings: (previous?: QuestionDraft) => Settings
  validateSettings: (question: QuestionDraft) => string | null
  renderSettings: (
    question: QuestionDraft,
    onChange: (patch: Partial<QuestionDraft>) => void,
    /** Id of the settings error message shown by the card, or null when the settings are valid. */
    errorId: string | null,
  ) => ReactNode
}

function validateChoiceOptions(question: QuestionDraft): string | null {
  const options = question.options.map((o) => o.trim())
  if (options.length < surveyRules.minChoiceOptions) return `Dodajte barem ${surveyRules.minChoiceOptions} opcije.`
  if (options.length > surveyRules.maxChoiceOptions) return `Najviše ${surveyRules.maxChoiceOptions} opcija.`
  if (options.some((o) => !o)) return 'Popunite sve opcije ili obrišite prazne.'
  if (options.some((o) => o.length > surveyRules.optionTextMaxLength))
    return `Opcija može imati najviše ${surveyRules.optionTextMaxLength} znakova.`
  if (new Set(options.map((o) => o.toLocaleLowerCase('hr'))).size !== options.length) return 'Opcije se ne smiju ponavljati.'
  return null
}

// Both choice types share the same settings; switching between them keeps the options already typed.
function choiceDefinition(type: QuestionType, label: string, multiple: boolean): QuestionTypeDefinition {
  return {
    type,
    label,
    initialSettings: (previous) => ({
      options: previous && previous.options.length >= surveyRules.minChoiceOptions ? previous.options : ['', ''],
      scaleMax: null,
    }),
    validateSettings: validateChoiceOptions,
    renderSettings: (question, onChange, errorId) => (
      <ChoiceOptionsEditor
        options={question.options}
        multiple={multiple}
        errorId={errorId}
        onChange={(options) => onChange({ options })}
      />
    ),
  }
}

const textDefinition: QuestionTypeDefinition = {
  type: 'Text',
  label: 'Tekstualno',
  initialSettings: () => ({ options: [], scaleMax: null }),
  validateSettings: () => null,
  renderSettings: () => null,
}

const ratingDefinition: QuestionTypeDefinition = {
  type: 'Rating',
  label: 'Ocjena',
  initialSettings: () => ({ options: [], scaleMax: surveyRules.ratingScales[0] }),
  validateSettings: (question) =>
    question.scaleMax !== null && (surveyRules.ratingScales as readonly number[]).includes(question.scaleMax)
      ? null
      : 'Odaberite skalu.',
  renderSettings: (question, onChange) => (
    <RatingScaleEditor
      idPrefix={question.key}
      value={question.scaleMax ?? surveyRules.ratingScales[0]}
      onChange={(scaleMax) => onChange({ scaleMax })}
    />
  ),
}

// SOLID – O (Open/Closed): ovo je JEDINO mjesto koje zna koji tipovi pitanja postoje.
// Novi tip (npr. "Da/Ne") = nova definicija i jedan redak ovdje; stranica, kartica pitanja
// i postojeći editori se ne mijenjaju (nema switch-a po tipu nigdje drugdje).
export const questionTypes: Record<QuestionType, QuestionTypeDefinition> = {
  SingleChoice: choiceDefinition('SingleChoice', 'Jednostruki izbor', false),
  MultipleChoice: choiceDefinition('MultipleChoice', 'Višestruki izbor', true),
  Text: textDefinition,
  Rating: ratingDefinition,
}

export const questionTypeList: QuestionTypeDefinition[] = Object.values(questionTypes)
