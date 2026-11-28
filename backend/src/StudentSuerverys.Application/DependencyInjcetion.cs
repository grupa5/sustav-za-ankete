using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace StudentSuerverys.Application;

public static class DependencyInjcetion
{
    public static IServiceCollection AddDiApplication(this IServiceCollection services)
    {
        
        services.AddMediator(services => services.ServiceLifetime = ServiceLifetime.Scoped);

        return services;
    }
}