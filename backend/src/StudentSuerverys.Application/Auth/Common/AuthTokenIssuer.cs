using StudentSuerverys.Application.Common.Interfaces;
using StudentSurveys.Core.Entities;

namespace StudentSuerverys.Application.Auth.Common;

public sealed class AuthTokenIssuer(IDbContext dbContext, ITokenService tokenService)
{
    public IssuedTokens Issue(User user, Guid sessionId, DateTime utcNow)
    {
        var refreshToken = tokenService.GenerateRefreshToken();
        var refreshTokenExpiresAt = utcNow.Add(tokenService.RefreshTokenLifetime);

        dbContext.RefreshTokens.Add(RefreshToken.Issue(
            user.Id,
            sessionId,
            tokenService.HashRefreshToken(refreshToken),
            refreshTokenExpiresAt,
            utcNow));

        var accessToken = tokenService.CreateAccessToken(user, sessionId);

        return new IssuedTokens(
            accessToken.Token,
            accessToken.ExpiresAt,
            refreshToken,
            refreshTokenExpiresAt);
    }
}
