using StudentSuerverys.Application.Surveys.Common;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.QuestionTypes;

// SOLID – L (Liskov Substitution): zajednička bazna klasa za pitanja s ponuđenim odgovorima.
// SingleChoiceRules i MultipleChoiceRules NE mijenjaju njezino ponašanje – samo kažu koji
// tip pokrivaju. Zato se svaka podklasa može koristiti svugdje gdje se očekuje
// ChoiceQuestionRules (ili IQuestionTypeRules) i program radi jednako ispravno.
// (Suprotno od primjera Kvadrat/Pravokutnik s predavanja: podklasa ne pooštrava pravila.)
public abstract class ChoiceQuestionRules : IQuestionTypeRules
{
    public abstract QuestionType Type { get; }

    public IReadOnlyList<QuestionRuleViolation> Validate(QuestionInput question)
    {
        var violations = new List<QuestionRuleViolation>();
        var options = question.Options ?? [];

        if (options.Count < SurveyRules.MinChoiceOptions || options.Count > SurveyRules.MaxChoiceOptions)
        {
            violations.Add(new QuestionRuleViolation(
                nameof(QuestionInput.Options),
                $"A choice question must have between {SurveyRules.MinChoiceOptions} and {SurveyRules.MaxChoiceOptions} options."));
        }

        if (options.Any(string.IsNullOrWhiteSpace))
        {
            violations.Add(new QuestionRuleViolation(nameof(QuestionInput.Options), "Options must not be empty."));
        }

        if (options.Any(o => o is not null && o.Trim().Length > SurveyRules.OptionTextMaxLength))
        {
            violations.Add(new QuestionRuleViolation(
                nameof(QuestionInput.Options),
                $"An option must be at most {SurveyRules.OptionTextMaxLength} characters long."));
        }

        if (options
            .Where(o => !string.IsNullOrWhiteSpace(o))
            .GroupBy(o => o.Trim(), StringComparer.OrdinalIgnoreCase)
            .Any(g => g.Count() > 1))
        {
            violations.Add(new QuestionRuleViolation(nameof(QuestionInput.Options), "Options must be unique."));
        }

        if (question.ScaleMax is not null)
        {
            violations.Add(new QuestionRuleViolation(
                nameof(QuestionInput.ScaleMax),
                "A choice question must not have a rating scale."));
        }

        return violations;
    }
}

public sealed class SingleChoiceRules : ChoiceQuestionRules
{
    public override QuestionType Type => QuestionType.SingleChoice;
}

public sealed class MultipleChoiceRules : ChoiceQuestionRules
{
    public override QuestionType Type => QuestionType.MultipleChoice;
}
