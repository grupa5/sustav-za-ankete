using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSurveys.Infrastructure.Authentication;

namespace StudentSurveys.Api.Authentication;

public static class AuthenticationDependencyInjection
{
    public static IServiceCollection AddApiAuthentication(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((options, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;

                options.MapInboundClaims = false;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = JwtTokenService.CreateSigningKey(jwt.SigningKey),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = AuthClaimTypes.UserId,
                    RoleClaimType = AuthClaimTypes.Role,
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = ValidateSessionAsync,
                };
            });

        return services;
    }

    private static async Task ValidateSessionAsync(TokenValidatedContext context)
    {
        var principal = context.Principal;

        if (!Guid.TryParse(principal?.FindFirstValue(AuthClaimTypes.UserId), out var userId) ||
            !Guid.TryParse(principal?.FindFirstValue(AuthClaimTypes.SessionId), out var sessionId))
        {
            context.Fail("Token is missing the sub or sid claim.");
            return;
        }

        var dbContext = context.HttpContext.RequestServices.GetRequiredService<IDbContext>();
        var timeProvider = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>();
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var sessionIsActive = await dbContext.RefreshTokens.AnyAsync(
            t => t.SessionId == sessionId
                 && t.UserId == userId
                 && t.RevokedAt == null
                 && t.ExpiresAt > now
                 && t.User.IsActive,
            context.HttpContext.RequestAborted);

        if (!sessionIsActive)
        {
            context.Fail("Session has ended.");
        }
    }
}
