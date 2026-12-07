using System.Security.Claims;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSurveys.Infrastructure.Authentication;

namespace StudentSurveys.Api.Authentication;

public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid? UserId =>
        Guid.TryParse(httpContextAccessor.HttpContext?.User.FindFirstValue(AuthClaimTypes.UserId), out var id)
            ? id
            : null;

    public Guid? SessionId =>
        Guid.TryParse(httpContextAccessor.HttpContext?.User.FindFirstValue(AuthClaimTypes.SessionId), out var id)
            ? id
            : null;
}
