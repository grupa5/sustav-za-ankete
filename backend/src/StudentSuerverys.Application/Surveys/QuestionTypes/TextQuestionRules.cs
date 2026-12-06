using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.QuestionTypes;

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
