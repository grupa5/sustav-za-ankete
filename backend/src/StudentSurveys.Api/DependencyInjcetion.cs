using StudentSuerverys.Application;
using StudentSurveys.Api.Authentication;
using StudentSurveys.Api.Authorization;
using StudentSurveys.Api.ErrorHandling;
using StudentSurveys.Infrastructure;

namespace StudentSurveys.Api;

public static class DependencyInjcetion
{
    public static IServiceCollection AddDiApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDiInfrastructure(configuration)
                .AddDiApplication();

        services.AddApiAuthentication();
        services.AddApiAuthorization();

        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddControllers();

        return services;
    }
}
