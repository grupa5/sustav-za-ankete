using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.QuestionTypes;

// SOLID – I (Interface Segregation): validatoru treba samo "daj mi pravila za ovaj tip",
// pa sučelje ima jednu metodu – ne dobiva pristup popisu svih pravila ni registraciji.
public interface IQuestionTypeRulesProvider
{
    IQuestionTypeRules? Find(QuestionType type);
}

// SOLID – O (Open/Closed): provider ne zna koji tipovi postoje – dobiva ih iz DI-ja
// (IEnumerable<IQuestionTypeRules>). Novi tip pitanja ne traži nikakvu izmjenu ove klase.
// SOLID – D (Dependency Inversion): ovisi o apstrakciji IQuestionTypeRules, a ne o
// konkretnim klasama SingleChoiceRules, RatingQuestionRules…
public sealed class QuestionTypeRulesProvider(IEnumerable<IQuestionTypeRules> rules) : IQuestionTypeRulesProvider
{
    // ToDictionary baca iznimku već pri pokretanju ako su dva pravila registrirana za isti tip.
    private readonly IReadOnlyDictionary<QuestionType, IQuestionTypeRules> _rulesByType =
        rules.ToDictionary(r => r.Type);

    public IQuestionTypeRules? Find(QuestionType type) => _rulesByType.GetValueOrDefault(type);
}
