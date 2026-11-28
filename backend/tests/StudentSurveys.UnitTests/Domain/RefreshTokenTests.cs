using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Exceptions;

namespace StudentSurveys.UnitTests.Domain;

public class RefreshTokenTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Issue_creates_active_token()
    {
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();

        var token = RefreshToken.Issue(userId, sessionId, "hash", Now.AddDays(7), Now);

        Assert.Equal(userId, token.UserId);
        Assert.Equal(sessionId, token.SessionId);
        Assert.Equal("hash", token.TokenHash);
        Assert.True(token.IsActive(Now));
        Assert.False(token.IsRevoked);
    }

    [Fact]
    public void Issue_with_expiry_in_the_past_throws()
    {
        Assert.Throws<DomainException>(() =>
            RefreshToken.Issue(Guid.NewGuid(), Guid.NewGuid(), "hash", Now, Now));
    }

    [Fact]
    public void Issue_with_empty_ids_or_hash_throws()
    {
        Assert.Throws<DomainException>(() => RefreshToken.Issue(Guid.Empty, Guid.NewGuid(), "hash", Now.AddDays(1), Now));
        Assert.Throws<DomainException>(() => RefreshToken.Issue(Guid.NewGuid(), Guid.Empty, "hash", Now.AddDays(1), Now));
        Assert.Throws<DomainException>(() => RefreshToken.Issue(Guid.NewGuid(), Guid.NewGuid(), "", Now.AddDays(1), Now));
    }

    [Fact]
    public void Token_is_not_active_after_expiry()
    {
        var token = RefreshToken.Issue(Guid.NewGuid(), Guid.NewGuid(), "hash", Now.AddDays(7), Now);

        Assert.False(token.IsActive(Now.AddDays(7)));
    }

    [Fact]
    public void Revoke_keeps_first_revocation_time()
    {
        var token = RefreshToken.Issue(Guid.NewGuid(), Guid.NewGuid(), "hash", Now.AddDays(7), Now);

        token.Revoke(Now.AddMinutes(1));
        token.Revoke(Now.AddMinutes(5));

        Assert.True(token.IsRevoked);
        Assert.False(token.IsActive(Now.AddMinutes(10)));
        Assert.Equal(Now.AddMinutes(1), token.RevokedAt);
    }
}
