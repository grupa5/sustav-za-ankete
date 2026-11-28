using Microsoft.IdentityModel.JsonWebTokens;

namespace StudentSurveys.Infrastructure.Authentication;

public static class AuthClaimTypes
{
    public const string UserId = JwtRegisteredClaimNames.Sub;
    public const string Email = JwtRegisteredClaimNames.Email;
    public const string Role = "role";
    public const string SessionId = JwtRegisteredClaimNames.Sid;
}
