// Client-side limits mirror the backend (StudentSurveys.Core/Constants/SurveyRules.cs).
// The backend stays the source of truth; these only give faster feedback in Croatian.
export const surveyRules = {
  titleMaxLength: 200,
  descriptionMaxLength: 1000,
  maxQuestions: 20,
  questionTextMaxLength: 500,
  minChoiceOptions: 2,
  maxChoiceOptions: 20,
  optionTextMaxLength: 200,
  ratingScales: [5, 7, 10] as const,
}
