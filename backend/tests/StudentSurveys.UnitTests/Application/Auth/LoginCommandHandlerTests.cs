using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Auth.Commands.Login;
using StudentSurveys.Core.Constants;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.Auth;

public class LoginCommandHandlerTests : IDisposable
{
    private readonly HandlerTestContext _context = new();
    private readonly LoginCommandHandler _handler;

    public LoginCommandHandlerTests()
    {
        _handler = new LoginCommandHandler(_context.Db, _context.Passwords, _context.Issuer, _context.Time, _context.Audit);
    }

    private Task<StudentSuerverys.Application.Common.Results.Result<LoginResponse>> Login(string password, string email = "ana.anic@algebra.hr") =>
        _handler.Handle(new LoginCommand(email, password), CancellationToken.None).AsTask();

    [Fact]
    public async Task Valid_credentials_return_tokens_and_store_hashed_refresh_token()
    {
        await _context.SeedAsync(TestUsers.Student());

        var result = await Login(TestUsers.Password, email: "  ANA.ANIC@algebra.hr ");

        Assert.True(result.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(result.Value.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(result.Value.RefreshToken));
        Assert.Equal("Bearer", result.Value.TokenType);
        Assert.Equal(_context.Now.AddMinutes(15), result.Value.AccessTokenExpiresAt);
        Assert.Equal(_context.Now.AddDays(7), result.Value.RefreshTokenExpiresAt);

        var stored = await _context.Db.RefreshTokens.SingleAsync();
        Assert.Equal(_context.Tokens.HashRefreshToken(result.Value.RefreshToken), stored.TokenHash);
        Assert.NotEqual(result.Value.RefreshToken, stored.TokenHash);

        var user = await _context.Db.Users.SingleAsync();
        Assert.Equal(_context.Now, user.LastLoginAt);
    }

    [Fact]
    public async Task Unknown_email_returns_invalid_credentials()
    {
        var result = await Login(TestUsers.Password, email: "nobody@algebra.hr");

        Assert.Equal(AuthErrors.InvalidCredentials, result.Error);
    }

    [Fact]
    public async Task Wrong_password_returns_invalid_credentials_and_counts_attempt()
    {
        await _context.SeedAsync(TestUsers.Student());

        var result = await Login("wrong");

        Assert.Equal(AuthErrors.InvalidCredentials, result.Error);
        Assert.Equal(1, (await _context.Db.Users.SingleAsync()).FailedLoginAttempts);
        Assert.Empty(_context.Db.RefreshTokens);
    }

    [Fact]
    public async Task Fifth_wrong_password_locks_account_for_15_minutes()
    {
        await _context.SeedAsync(TestUsers.Student());

        for (var i = 0; i < UserRules.MaxFailedLoginAttempts - 1; i++)
        {
            Assert.Equal(AuthErrors.InvalidCredentials.Code, (await Login("wrong")).Error.Code);
        }

        var fifth = await Login("wrong");
        Assert.Equal("Auth.AccountLocked", fifth.Error.Code);

        var correctWhileLocked = await Login(TestUsers.Password);
        Assert.Equal("Auth.AccountLocked", correctWhileLocked.Error.Code);

        _context.Time.Advance(UserRules.LockoutDuration);

        Assert.True((await Login(TestUsers.Password)).IsSuccess);
    }

    [Fact]
    public async Task Deactivated_user_cannot_log_in()
    {
        var user = TestUsers.Student();
        user.Deactivate();
        await _context.SeedAsync(user);

        var result = await Login(TestUsers.Password);

        Assert.Equal(AuthErrors.AccountDeactivated, result.Error);
    }

    [Fact]
    public async Task Deactivated_user_with_wrong_password_gets_invalid_credentials()
    {
        var user = TestUsers.Student();
        user.Deactivate();
        await _context.SeedAsync(user);

        var result = await Login("wrong");

        Assert.Equal(AuthErrors.InvalidCredentials, result.Error);
    }

    [Fact]
    public async Task Each_login_starts_a_new_session()
    {
        await _context.SeedAsync(TestUsers.Student());

        await Login(TestUsers.Password);
        await Login(TestUsers.Password);

        var sessions = await _context.Db.RefreshTokens.Select(t => t.SessionId).Distinct().CountAsync();
        Assert.Equal(2, sessions);
    }

    public void Dispose() => _context.Dispose();
}
