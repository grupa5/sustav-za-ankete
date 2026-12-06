using Microsoft.Extensions.DependencyInjection;
using StudentSuerverys.Application.Surveys.QuestionTypes;

namespace StudentSuerverys.Application.Surveys;

// SOLID – D (Dependency Inversion): ovo je jedino mjesto koje zna koje KONKRETNE klase stoje
// iza apstrakcija. Ostatak koda ovisi samo o sučeljima.
// SOLID – O (Open/Closed): novi tip pitanja = nova klasa + JEDNA nova linija ovdje.
public static class SurveysDependencyInjection
{
    public static IServiceCollection AddSurveys(this IServiceCollection services)
    {
        services.AddSingleton<IQuestionTypeRules, SingleChoiceRules>();
        services.AddSingleton<IQuestionTypeRules, MultipleChoiceRules>();
        services.AddSingleton<IQuestionTypeRules, TextQuestionRules>();
        services.AddSingleton<IQuestionTypeRules, RatingQuestionRules>();

        services.AddSingleton<IQuestionTypeRulesProvider, QuestionTypeRulesProvider>();

        return services;
    }
}
