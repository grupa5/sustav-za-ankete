using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.QuestionTypes;

public interface IQuestionTypeRulesProvider
{
    IQuestionTypeRules? Find(QuestionType type);
}

public sealed class QuestionTypeRulesProvider(IEnumerable<IQuestionTypeRules> rules) : IQuestionTypeRulesProvider
{
    private readonly IReadOnlyDictionary<QuestionType, IQuestionTypeRules> _rulesByType =
        rules.ToDictionary(r => r.Type);

    public IQuestionTypeRules? Find(QuestionType type) => _rulesByType.GetValueOrDefault(type);
}
