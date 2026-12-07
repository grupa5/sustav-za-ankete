using FluentValidation;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using StudentSuerverys.Application.Auth.Common;
using StudentSuerverys.Application.Common.Behaviors;
using StudentSuerverys.Application.Password.Rules;
using StudentSuerverys.Application.Surveys;

namespace StudentSuerverys.Application;

public static class DependencyInjcetion
{
    public static IServiceCollection AddDiApplication(this IServiceCollection services)
    {
        services.AddMediator((MediatorOptions options) =>
        {
            options.ServiceLifetime = ServiceLifetime.Scoped;
            options.PipelineBehaviors = [typeof(ValidationBehavior<,>)];
        });

        services.AddValidatorsFromAssembly(typeof(DependencyInjcetion).Assembly);

        services.AddScoped<AuthTokenIssuer>();
        services.AddSingleton(TimeProvider.System);

        services.AddSurveys();
        services.AddSingleton<IPasswordRule, MinimumLengthRule>();
        services.AddSingleton<IPasswordRule, NotSameAsCurrentRule>();

        return services;
    }
}
