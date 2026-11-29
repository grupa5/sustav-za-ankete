namespace StudentSurveys.Api.Extensions;

public static class CorsExtensions
{
    public const string FrontendCorsPolicy = "Frontend";

    // Allows the React app (served from another origin) to call the API from the browser.
    // Origins come from configuration: Cors:AllowedOrigins, comma separated.
    public static IServiceCollection AddFrontendCors(this IServiceCollection services, IConfiguration configuration)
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
