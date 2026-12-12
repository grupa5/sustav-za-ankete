using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Auth.Commands.Register;
using StudentSurveys.Core.Enums;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.Auth;

public class RegisterCommandHandlerTests : IDisposable
{
    private readonly HandlerTestContext _context = new();
    private readonly RegisterCommandHandler _handler;

    public RegisterCommandHandlerTests()
    {
        _handler = new RegisterCommandHandler(_context.Db, _context.Passwords, _context.Audit);
    }

    private static RegisterCommand Command(
        string email = "ana.anic@algebra.hr",
        string username = "ana.anic",
        string jmbag = "0036512345") =>
        new(email, username, "secret1", "Ana", "Anić", jmbag);

    [Fact]
    public async Task Registers_student_with_hashed_password()
    {
        var result = await _handler.Handle(Command(email: "Ana.Anic@Algebra.hr"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("ana.anic@algebra.hr", result.Value.Email);
        Assert.Equal(nameof(UserRole.Student), result.Value.Role);

        var saved = await _context.Db.Users.SingleAsync();
        Assert.Equal(FakePasswordService.Prefix + "secret1", saved.PasswordHash);
        Assert.NotEqual("secret1", saved.PasswordHash);
    }

    [Fact]
    public async Task Duplicate_email_returns_conflict()
    {
        await _context.SeedAsync(TestUsers.Student(email: "ana.anic@algebra.hr", username: "other", jmbag: "1111111111"));

        var result = await _handler.Handle(Command(email: "ANA.ANIC@algebra.hr"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthErrors.EmailTaken, result.Error);
    }

    [Fact]
    public async Task Duplicate_username_returns_conflict()
    {
        await _context.SeedAsync(TestUsers.Student(email: "other@algebra.hr", username: "ana.anic", jmbag: "1111111111"));

        var result = await _handler.Handle(Command(), CancellationToken.None);

        Assert.Equal(AuthErrors.UsernameTaken, result.Error);
    }

    [Fact]
    public async Task Duplicate_jmbag_returns_conflict()
    {
        await _context.SeedAsync(TestUsers.Student(email: "other@algebra.hr", username: "other", jmbag: "0036512345"));

        var result = await _handler.Handle(Command(), CancellationToken.None);

        Assert.Equal(AuthErrors.JmbagTaken, result.Error);
    }

    public void Dispose() => _context.Dispose();
}
