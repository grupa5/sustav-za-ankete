using FluentValidation;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using StudentSuerverys.Application.Auth.Common;
using StudentSuerverys.Application.Common.Behaviors;
using StudentSuerverys.Application.Surveys;
using StudentSuerverys.Application.Password;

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
        services.AddPasswordPolicy();
        services.AddSingleton(TimeProvider.System);

        services.AddSurveys();

        return services;
    }
}
