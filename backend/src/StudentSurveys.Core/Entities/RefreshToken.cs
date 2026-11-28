using StudentSurveys.Core.Common;
using StudentSurveys.Core.Exceptions;

namespace StudentSurveys.Core.Entities;

public class RefreshToken : BaseEntity
{
    private RefreshToken()
    {
    }

    public Guid UserId { get; private set; }

    public User User { get; private set; } = null!;

    public Guid SessionId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public DateTime ExpiresAt { get; private set; }

    public DateTime? RevokedAt { get; private set; }

    public bool IsRevoked => RevokedAt is not null;

    public static RefreshToken Issue(Guid userId, Guid sessionId, string tokenHash, DateTime expiresAt, DateTime utcNow)
    {
        if (expiresAt <= utcNow)
        {
            throw new DomainException("A refresh token must expire in the future.");
        }

        return new RefreshToken
        {
            UserId = Guard.NotEmpty(userId, nameof(UserId)),
            SessionId = Guard.NotEmpty(sessionId, nameof(SessionId)),
            TokenHash = Guard.NotEmpty(tokenHash, nameof(TokenHash)),
            ExpiresAt = expiresAt,
        };
    }

    public bool IsActive(DateTime utcNow) => !IsRevoked && ExpiresAt > utcNow;

    public void Revoke(DateTime utcNow)
    {
        RevokedAt ??= utcNow;
    }
}
