using StudentSuerverys.Application.Surveys.Common;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.QuestionTypes;

// SOLID – S (Single Responsibility): klasa zna samo pravila ocjenskog pitanja (skala 1–5, 1–7 ili 1–10).
// SOLID – L (Liskov Substitution): poštuje isti ugovor kao ostala pravila – povrede vraća, ne baca ih.
public sealed class RatingQuestionRules : IQuestionTypeRules
{
    public QuestionType Type => QuestionType.Rating;

    public IReadOnlyList<QuestionRuleViolation> Validate(QuestionInput question)
    {
        var violations = new List<QuestionRuleViolation>();

        if (question.ScaleMax is not { } scale || !SurveyRules.AllowedRatingScales.Contains(scale))
        {
            violations.Add(new QuestionRuleViolation(
                nameof(QuestionInput.ScaleMax),
                $"A rating question must have a scale of {string.Join(", ", SurveyRules.AllowedRatingScales)}."));
        }

        if (question.Options is { Count: > 0 })
        {
            violations.Add(new QuestionRuleViolation(
                nameof(QuestionInput.Options),
                "A rating question must not have options."));
        }

        return violations;
    }
}
