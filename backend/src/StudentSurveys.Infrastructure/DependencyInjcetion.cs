using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSurveys.Infrastructure.Persistence;

namespace StudentSurveys.Infrastructure;

public static class DependencyInjcetion
{
    public static IServiceCollection AddDiInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'DefaultConnection' nije postavljen. " +
                "Postavi ga u appsettings.Development.json ili kroz varijablu ConnectionStrings__DefaultConnection.");
        }

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));

        services.AddScoped<IDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());

        return services;
    }
}
