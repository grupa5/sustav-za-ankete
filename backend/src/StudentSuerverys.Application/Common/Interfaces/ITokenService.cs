using StudentSurveys.Core.Entities;

namespace StudentSuerverys.Application.Common.Interfaces;

public interface ITokenService
{
    TimeSpan RefreshTokenLifetime { get; }

    IssuedAccessToken CreateAccessToken(User user, Guid sessionId);

    string GenerateRefreshToken();

    string HashRefreshToken(string refreshToken);
}

public sealed record IssuedAccessToken(string Token, DateTime ExpiresAt);
