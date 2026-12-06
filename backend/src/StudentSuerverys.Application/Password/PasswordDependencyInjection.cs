using Microsoft.Extensions.DependencyInjection;
using StudentSuerverys.Application.Password.Rules;

namespace StudentSuerverys.Application.Password;

public static class PasswordDependencyInjection
{
    // SOLID – O (Open/Closed): ovo je jedino mjesto koje se mijenja kad se doda novo pravilo za lozinku – handler i postojeća pravila ostaju netaknuti.
    // SOLID – D (Dependency Inversion): handler ovisi o IEnumerable<IPasswordRule>, a konkretna pravila ovdje spaja DI kontejner.
    public static IServiceCollection AddPasswordPolicy(this IServiceCollection services)
    {
        // Rules run in registration order; the first failing rule is reported.
        services.AddSingleton<IPasswordRule, MinimumLengthRule>();
        services.AddSingleton<IPasswordRule, NotSameAsCurrentRule>();

        return services;
    }
}
