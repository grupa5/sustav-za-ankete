using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Password;
using StudentSuerverys.Application.Password.Commands.ChangePassword;
using StudentSuerverys.Application.Password.Rules;
using StudentSuerverys.Application.Users;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Entities;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.Password;

public class ChangePasswordCommandHandlerTests : IDisposable
{
    private const string NewPassword = "novaLozinka1";

    private readonly HandlerTestContext _context = new();

    private static IPasswordRule[] RealRules() => [new MinimumLengthRule(), new NotSameAsCurrentRule()];

    private ChangePasswordCommandHandler Handler(
        Guid? userId,
        IEnumerable<IPasswordRule>? rules = null,
        IPasswordService? passwords = null,
        Guid? sessionId = null) =>
        new(_context.Db, new FakeCurrentUser(userId, sessionId), passwords ?? _context.Passwords, rules ?? RealRules(), _context.Time);

    private RefreshToken Token(Guid userId, Guid sessionId, string hash) =>
        RefreshToken.Issue(userId, sessionId, hash, _context.Now.AddDays(7), _context.Now);

    private string StoredHash(Guid userId)
    {
        _context.Db.ChangeTracker.Clear();
        return _context.Db.Users.Single(u => u.Id == userId).PasswordHash;
    }

    [Fact]
    public async Task Correct_current_password_stores_hash_of_new_password()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);

        var result = await Handler(user.Id).Handle(new ChangePasswordCommand(TestUsers.Password, NewPassword), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var hash = StoredHash(user.Id);
        Assert.Equal(PasswordCheckResult.Success, _context.Passwords.VerifyPassword(hash, NewPassword));
        Assert.Equal(PasswordCheckResult.Failed, _context.Passwords.VerifyPassword(hash, TestUsers.Password));
    }

    [Fact]
    public async Task New_password_is_never_stored_as_plain_text()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);

        await Handler(user.Id).Handle(new ChangePasswordCommand(TestUsers.Password, NewPassword), CancellationToken.None);

        Assert.NotEqual(NewPassword, StoredHash(user.Id));
    }

    [Fact]
    public async Task Wrong_current_password_returns_error_and_keeps_old_password()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);

        var result = await Handler(user.Id).Handle(new ChangePasswordCommand("wrong-password", NewPassword), CancellationToken.None);

        Assert.Equal(PasswordErrors.InvalidCurrentPassword, result.Error);
        Assert.Equal(user.PasswordHash, StoredHash(user.Id));
    }

    [Fact]
    public async Task Wrong_current_password_does_not_count_as_failed_login()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);

        for (var i = 0; i < UserRules.MaxFailedLoginAttempts + 1; i++)
        {
            await Handler(user.Id).Handle(new ChangePasswordCommand("wrong-password", NewPassword), CancellationToken.None);
        }

        _context.Db.ChangeTracker.Clear();
        var saved = _context.Db.Users.Single(u => u.Id == user.Id);
        Assert.Equal(0, saved.FailedLoginAttempts);
        Assert.Null(saved.LockoutEndsAt);
    }

    [Fact]
    public async Task New_password_equal_to_current_returns_error()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);

        var result = await Handler(user.Id).Handle(new ChangePasswordCommand(TestUsers.Password, TestUsers.Password), CancellationToken.None);

        Assert.Equal(PasswordErrors.SameAsCurrent, result.Error);
    }

    [Fact]
    public async Task Too_short_new_password_returns_error_and_keeps_old_password()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);

        var result = await Handler(user.Id).Handle(new ChangePasswordCommand(TestUsers.Password, "abcd"), CancellationToken.None);

        Assert.Equal(PasswordErrors.TooShort, result.Error);
        Assert.Equal(user.PasswordHash, StoredHash(user.Id));
    }

    [Fact]
    public async Task Rehash_needed_counts_as_a_correct_current_password()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);

        var result = await Handler(user.Id, passwords: new RehashNeededPasswordService())
            .Handle(new ChangePasswordCommand(TestUsers.Password, NewPassword), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(PasswordCheckResult.Success, _context.Passwords.VerifyPassword(StoredHash(user.Id), NewPassword));
    }

    [Fact]
    public async Task Not_authenticated_returns_error()
    {
        var result = await Handler(null).Handle(new ChangePasswordCommand(TestUsers.Password, NewPassword), CancellationToken.None);

        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
    }

    [Fact]
    public async Task Unknown_user_returns_not_found()
    {
        var result = await Handler(Guid.NewGuid()).Handle(new ChangePasswordCommand(TestUsers.Password, NewPassword), CancellationToken.None);

        Assert.Equal(UserErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task Injected_rule_can_block_the_change()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);
        var blocking = new FakeRule(Error.Validation("Test.Blocked", "Blokirano."));

        var result = await Handler(user.Id, [blocking]).Handle(new ChangePasswordCommand(TestUsers.Password, NewPassword), CancellationToken.None);

        Assert.Equal(blocking.Result, result.Error);
        Assert.Equal(user.PasswordHash, StoredHash(user.Id));
    }

    [Fact]
    public async Task Rules_receive_current_and_new_password_and_username()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);
        var rule = new FakeRule(null);

        await Handler(user.Id, [rule]).Handle(new ChangePasswordCommand(TestUsers.Password, NewPassword), CancellationToken.None);

        Assert.Equal([new PasswordChangeContext(TestUsers.Password, NewPassword, user.Username)], rule.Calls);
    }

    [Fact]
    public async Task Rules_are_not_checked_when_current_password_is_wrong()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);
        var rule = new FakeRule(null);

        await Handler(user.Id, [rule]).Handle(new ChangePasswordCommand("wrong-password", NewPassword), CancellationToken.None);

        Assert.Empty(rule.Calls);
    }

    [Fact]
    public async Task Response_contains_change_time_and_number_of_revoked_sessions()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);

        var result = await Handler(user.Id).Handle(new ChangePasswordCommand(TestUsers.Password, NewPassword), CancellationToken.None);

        Assert.Equal(_context.Now, result.Value.ChangedAt);
        Assert.Equal(0, result.Value.RevokedSessions);
    }

    [Fact]
    public async Task Other_sessions_are_revoked_and_current_session_stays_active()
    {
        var user = TestUsers.Student();
        var otherUser = TestUsers.Student("iva@algebra.hr", "iva", "0036599999");
        var current = Guid.NewGuid();
        var second = Guid.NewGuid();
        var third = Guid.NewGuid();
        await _context.SeedAsync(
            user,
            otherUser,
            Token(user.Id, current, "current"),
            Token(user.Id, second, "second-a"),
            Token(user.Id, second, "second-b"),
            Token(user.Id, third, "third"),
            Token(otherUser.Id, Guid.NewGuid(), "other-user"));

        var result = await Handler(user.Id, sessionId: current)
            .Handle(new ChangePasswordCommand(TestUsers.Password, NewPassword), CancellationToken.None);

        Assert.Equal(2, result.Value.RevokedSessions);
        _context.Db.ChangeTracker.Clear();
        var tokens = _context.Db.RefreshTokens.ToList();
        Assert.Null(tokens.Single(t => t.TokenHash == "current").RevokedAt);
        Assert.Null(tokens.Single(t => t.TokenHash == "other-user").RevokedAt);
        Assert.All(
            tokens.Where(t => t.TokenHash is "second-a" or "second-b" or "third"),
            t => Assert.Equal(_context.Now, t.RevokedAt));
    }

    [Fact]
    public async Task Wrong_current_password_does_not_revoke_any_session()
    {
        var user = TestUsers.Student();
        var current = Guid.NewGuid();
        await _context.SeedAsync(user, Token(user.Id, current, "current"), Token(user.Id, Guid.NewGuid(), "other"));

        await Handler(user.Id, sessionId: current)
            .Handle(new ChangePasswordCommand("wrong-password", NewPassword), CancellationToken.None);

        _context.Db.ChangeTracker.Clear();
        Assert.All(_context.Db.RefreshTokens.ToList(), t => Assert.Null(t.RevokedAt));
    }

    public void Dispose() => _context.Dispose();

    private sealed class FakeRule(Error? result) : IPasswordRule
    {
        public Error? Result { get; } = result;

        public List<PasswordChangeContext> Calls { get; } = [];

        public Error? Check(PasswordChangeContext context)
        {
            Calls.Add(context);
            return Result;
        }
    }

    private sealed class RehashNeededPasswordService : IPasswordService
    {
        private readonly FakePasswordService _inner = new();

        public string HashPassword(string password) => _inner.HashPassword(password);

        public PasswordCheckResult VerifyPassword(string passwordHash, string password) =>
            _inner.VerifyPassword(passwordHash, password) == PasswordCheckResult.Success
                ? PasswordCheckResult.SuccessRehashNeeded
                : PasswordCheckResult.Failed;
    }
}
