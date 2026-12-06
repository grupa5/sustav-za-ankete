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
