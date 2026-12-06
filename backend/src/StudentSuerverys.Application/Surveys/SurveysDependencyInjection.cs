using Microsoft.Extensions.DependencyInjection;
using StudentSuerverys.Application.Surveys.QuestionTypes;

namespace StudentSuerverys.Application.Surveys;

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
