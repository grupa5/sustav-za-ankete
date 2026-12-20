using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using StudentSurveys.Api.Authentication;
using StudentSurveys.Infrastructure.Authentication;

namespace StudentSurveys.IntegrationTests.Authentication;

public class CurrentUserSessionIdTests
{
    private static CurrentUser For(HttpContext? context) =>
        new(new HttpContextAccessor { HttpContext = context });

    private static HttpContext WithClaims(params Claim[] claims) =>
        new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")) };

    [Fact]
    public void Session_id_is_read_from_the_token()
    {
        var sessionId = Guid.NewGuid();

        var currentUser = For(WithClaims(new Claim(AuthClaimTypes.SessionId, sessionId.ToString())));

        Assert.Equal(sessionId, currentUser.SessionId);
    }

    [Fact]
    public void Session_id_is_null_outside_a_request()
    {
        Assert.Null(For(null).SessionId);
    }

    [Fact]
    public void Session_id_is_null_when_the_token_has_none()
    {
        Assert.Null(For(WithClaims()).SessionId);
    }

    [Fact]
    public void Session_id_is_null_when_the_value_is_not_a_guid()
    {
        Assert.Null(For(WithClaims(new Claim(AuthClaimTypes.SessionId, "nije-guid"))).SessionId);
    }
}
