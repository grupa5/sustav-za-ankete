using StudentSuerverys.Application.Common.Interfaces;

namespace StudentSurveys.Api.Authorization;

public static class AuthorizationDependencyInjection
{
    public static IServiceCollection AddApiAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            foreach (var (policyName, roles) in Roles.RolesByPolicy)
            {
                options.AddPolicy(policyName, policy => policy
                    .RequireAuthenticatedUser()
                    .RequireRole(roles.Select(r => r.ToString())));
            }
        });

        services.AddSingleton<IPermissionService, PermissionService>();

        return services;
    }
}
