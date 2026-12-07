using Microsoft.Extensions.DependencyInjection;
using StudentSuerverys.Application.Password.Rules;

namespace StudentSuerverys.Application.Password;

public static class PasswordDependencyInjection
{
    public static IServiceCollection AddPasswordPolicy(this IServiceCollection services)
    {
        services.AddSingleton<IPasswordRule, MinimumLengthRule>();
        services.AddSingleton<IPasswordRule, NotSameAsCurrentRule>();

        return services;
    }
}
