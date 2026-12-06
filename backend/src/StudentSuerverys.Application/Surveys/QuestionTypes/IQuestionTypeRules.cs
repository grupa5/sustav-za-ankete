using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.QuestionTypes;

public interface IQuestionTypeRules
{
    QuestionType Type { get; }

    IReadOnlyList<QuestionRuleViolation> Validate(QuestionInput question);
}

public sealed record QuestionRuleViolation(string PropertyName, string Message);
