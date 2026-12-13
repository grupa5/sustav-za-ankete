using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Users.Import;
using StudentSurveys.Infrastructure.Auditing;
using StudentSurveys.Infrastructure.Authentication;
using StudentSurveys.Infrastructure.Import;
using StudentSurveys.Infrastructure.Persistence;
using StudentSurveys.Infrastructure.Persistence.Seeding;

namespace StudentSurveys.Infrastructure;

public static class DependencyInjcetion
{
    public static IServiceCollection AddDiInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not set. " +
                "Set it in appsettings.Development.json or via the ConnectionStrings__DefaultConnection variable.");
        }

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));

        services.AddScoped<IDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IPasswordService, PasswordService>();

        services.AddOptions<SeedOptions>()
            .Bind(configuration.GetSection(SeedOptions.SectionName));

        services.AddScoped<DatabaseSeeder>();

        services.AddOptions<AuditLogOptions>()
            .Bind(configuration.GetSection(AuditLogOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<AuditLogQueue>();
        services.AddSingleton<IAuditLogger>(sp => sp.GetRequiredService<AuditLogQueue>());
        services.AddHostedService<AuditLogWriter>();

        services.AddSingleton<IUserImportReader, CsvUserImportReader>();

        return services;
    }
}
