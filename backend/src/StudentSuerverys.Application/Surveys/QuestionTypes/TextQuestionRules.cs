using StudentSuerverys.Application.Surveys.Common;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.QuestionTypes;

// SOLID – S (Single Responsibility): klasa zna samo pravila tekstualnog pitanja.
// SOLID – L (Liskov Substitution): tekstualno pitanje nema opcije ni skalu, ali umjesto da
// baci NotSupportedException kad ih dobije, vraća običnu povredu pravila – baš kao i
// ostale implementacije. Pozivatelj se ne mora "čuvati" ove klase.
public sealed class TextQuestionRules : IQuestionTypeRules
{
    public QuestionType Type => QuestionType.Text;

    public IReadOnlyList<QuestionRuleViolation> Validate(QuestionInput question)
    {
        var violations = new List<QuestionRuleViolation>();

        if (question.Options is { Count: > 0 })
        {
            violations.Add(new QuestionRuleViolation(
                nameof(QuestionInput.Options),
                "A text question must not have options."));
        }

        if (question.ScaleMax is not null)
        {
            violations.Add(new QuestionRuleViolation(
                nameof(QuestionInput.ScaleMax),
                "A text question must not have a rating scale."));
        }

        return violations;
    }
}
