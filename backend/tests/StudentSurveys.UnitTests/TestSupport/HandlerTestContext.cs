using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using StudentSuerverys.Application.Auth.Common;
using StudentSurveys.Infrastructure.Authentication;
using StudentSurveys.Infrastructure.Persistence;

namespace StudentSurveys.UnitTests.TestSupport;

public sealed class HandlerTestContext : IDisposable
{
    public HandlerTestContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        Db = new ApplicationDbContext(options);

        Tokens = new JwtTokenService(
            Options.Create(new JwtOptions
            {
                Issuer = "test-issuer",
                Audience = "test-audience",
                SigningKey = "unit-test-signing-key-0123456789abcdef",
                AccessTokenMinutes = 15,
                RefreshTokenDays = 7,
            }),
            Time);

        Issuer = new AuthTokenIssuer(Db, Tokens);
    }

    public ApplicationDbContext Db { get; }

    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero));

    public DateTime Now => Time.GetUtcNow().UtcDateTime;

    public FakePasswordService Passwords { get; } = new();

    public FakeAuditLogger Audit { get; } = new();

    public JwtTokenService Tokens { get; }

    public AuthTokenIssuer Issuer { get; }

    public async Task SeedAsync(params object[] entities)
    {
        Db.AddRange(entities);
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
    }

    public void Dispose() => Db.Dispose();
}
