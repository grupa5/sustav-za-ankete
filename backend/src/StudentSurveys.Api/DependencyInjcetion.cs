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

        services.AddFrontendCors(configuration);

        return services;
    }

    public const string FrontendCorsPolicy = "Frontend";

    // Allows the React app (served from another origin) to call the API from the browser.
    // Origins come from configuration: Cors:AllowedOrigins, comma separated.
    private static IServiceCollection AddFrontendCors(this IServiceCollection services, IConfiguration configuration)
    {
        var origins = (configuration["Cors:AllowedOrigins"] ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy => policy
            .WithOrigins(origins)
            .WithHeaders("Content-Type", "Authorization")
            .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")));

        return services;
    }
}
