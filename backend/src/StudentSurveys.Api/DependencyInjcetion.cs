using StudentSuerverys.Application;
using StudentSurveys.Infrastructure;

namespace StudentSurveys.Api;

public static class DependencyInjcetion
{
    public static IServiceCollection AddDiApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDiInfrastructure(configuration)
                .AddDiApplication();
        
        
        services.AddControllers();

        return services;
    }
}