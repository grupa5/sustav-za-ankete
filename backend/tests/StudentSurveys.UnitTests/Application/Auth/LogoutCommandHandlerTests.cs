using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.Auth.Commands.Login;
using StudentSuerverys.Application.Auth.Commands.Logout;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.Auth;

public class LogoutCommandHandlerTests : IDisposable
{
    private readonly HandlerTestContext _context = new();
    private readonly LogoutCommandHandler _handler;

    public LogoutCommandHandlerTests()
    {
        _handler = new LogoutCommandHandler(_context.Db, _context.Tokens, _context.Time, _context.Audit);
    }

    [Fact]
    public async Task Logout_revokes_the_session()
    {
        await _context.SeedAsync(TestUsers.Student());
        var login = new LoginCommandHandler(_context.Db, _context.Passwords, _context.Issuer, _context.Time, _context.Audit);
        var tokens = (await login.Handle(new LoginCommand("ana.anic@algebra.hr", TestUsers.Password), CancellationToken.None)).Value;
        _context.Db.ChangeTracker.Clear();

        var result = await _handler.Handle(new LogoutCommand(tokens.RefreshToken), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True((await _context.Db.RefreshTokens.SingleAsync()).IsRevoked);
    }

    [Fact]
    public async Task Logout_twice_succeeds()
    {
        await _context.SeedAsync(TestUsers.Student());
        var login = new LoginCommandHandler(_context.Db, _context.Passwords, _context.Issuer, _context.Time, _context.Audit);
        var tokens = (await login.Handle(new LoginCommand("ana.anic@algebra.hr", TestUsers.Password), CancellationToken.None)).Value;

        await _handler.Handle(new LogoutCommand(tokens.RefreshToken), CancellationToken.None);
        var second = await _handler.Handle(new LogoutCommand(tokens.RefreshToken), CancellationToken.None);

        Assert.True(second.IsSuccess);
    }

    [Fact]
    public async Task Logout_with_unknown_token_succeeds()
    {
        var result = await _handler.Handle(new LogoutCommand("unknown"), CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Logout_does_not_affect_other_sessions()
    {
        await _context.SeedAsync(TestUsers.Student());
        var login = new LoginCommandHandler(_context.Db, _context.Passwords, _context.Issuer, _context.Time, _context.Audit);
        var first = (await login.Handle(new LoginCommand("ana.anic@algebra.hr", TestUsers.Password), CancellationToken.None)).Value;
        await login.Handle(new LoginCommand("ana.anic@algebra.hr", TestUsers.Password), CancellationToken.None);
        _context.Db.ChangeTracker.Clear();

        await _handler.Handle(new LogoutCommand(first.RefreshToken), CancellationToken.None);

        Assert.Single(await _context.Db.RefreshTokens.Where(t => t.RevokedAt == null).ToListAsync());
    }

    public void Dispose() => _context.Dispose();
}
