using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Auth.Commands.Login;
using StudentSuerverys.Application.Auth.Commands.RefreshTokens;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.Auth;

public class RefreshTokensCommandHandlerTests : IDisposable
{
    private readonly HandlerTestContext _context = new();
    private readonly RefreshTokensCommandHandler _handler;

    public RefreshTokensCommandHandlerTests()
    {
        _handler = new RefreshTokensCommandHandler(_context.Db, _context.Tokens, _context.Issuer, _context.Time);
    }

    private async Task<string> LoginAsync()
    {
        await _context.SeedAsync(TestUsers.Student());
        var login = new LoginCommandHandler(_context.Db, _context.Passwords, _context.Issuer, _context.Time, _context.Audit);
        var result = await login.Handle(new LoginCommand("ana.anic@algebra.hr", TestUsers.Password), CancellationToken.None);
        _context.Db.ChangeTracker.Clear();
        return result.Value.RefreshToken;
    }

    private Task<StudentSuerverys.Application.Common.Results.Result<RefreshTokensResponse>> Refresh(string token) =>
        _handler.Handle(new RefreshTokensCommand(token), CancellationToken.None).AsTask();

    [Fact]
    public async Task Valid_refresh_token_is_rotated_in_same_session()
    {
        var refreshToken = await LoginAsync();

        var result = await Refresh(refreshToken);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(refreshToken, result.Value.RefreshToken);

        var tokens = await _context.Db.RefreshTokens.ToListAsync();
        Assert.Equal(2, tokens.Count);
        Assert.Single(tokens.Select(t => t.SessionId).Distinct());
        Assert.Single(tokens, t => t.IsRevoked);
    }

    [Fact]
    public async Task Unknown_refresh_token_fails()
    {
        var result = await Refresh("does-not-exist");

        Assert.Equal(AuthErrors.InvalidRefreshToken, result.Error);
    }

    [Fact]
    public async Task Reusing_a_rotated_token_revokes_the_whole_session()
    {
        var first = await LoginAsync();
        var second = (await Refresh(first)).Value.RefreshToken;
        _context.Db.ChangeTracker.Clear();

        var reuse = await Refresh(first);
        _context.Db.ChangeTracker.Clear();

        Assert.Equal(AuthErrors.InvalidRefreshToken, reuse.Error);
        Assert.All(await _context.Db.RefreshTokens.ToListAsync(), t => Assert.True(t.IsRevoked));
        Assert.Equal(AuthErrors.InvalidRefreshToken, (await Refresh(second)).Error);
    }

    [Fact]
    public async Task Expired_refresh_token_fails()
    {
        var refreshToken = await LoginAsync();

        _context.Time.Advance(TimeSpan.FromDays(7));

        Assert.Equal(AuthErrors.InvalidRefreshToken, (await Refresh(refreshToken)).Error);
    }

    [Fact]
    public async Task Refresh_for_deactivated_user_fails()
    {
        var refreshToken = await LoginAsync();
        var user = await _context.Db.Users.SingleAsync();
        user.Deactivate();
        await _context.Db.SaveChangesAsync();
        _context.Db.ChangeTracker.Clear();

        Assert.Equal(AuthErrors.InvalidRefreshToken, (await Refresh(refreshToken)).Error);
    }

    public void Dispose() => _context.Dispose();
}
