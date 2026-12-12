using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Users;
using StudentSuerverys.Application.Users.Commands.UpdateCurrentUser;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.Users;

public class UpdateCurrentUserCommandHandlerTests : IDisposable
{
    private readonly HandlerTestContext _context = new();

    private UpdateCurrentUserCommandHandler Handler(Guid? userId) =>
        new(_context.Db, new FakeCurrentUser(userId), _context.Audit);

    [Fact]
    public async Task Updates_name_and_username_and_keeps_other_data()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);

        var result = await Handler(user.Id).Handle(new UpdateCurrentUserCommand(" Marko ", " Marić ", " marko.maric "), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var saved = _context.Db.Users.Single(u => u.Id == user.Id);
        Assert.Equal("Marko", saved.FirstName);
        Assert.Equal("Marić", saved.LastName);
        Assert.Equal("marko.maric", saved.Username);
        Assert.Equal(user.Email, saved.Email);
        Assert.Equal(user.Jmbag, saved.Jmbag);
        Assert.Equal(user.Role, saved.Role);
    }

    [Fact]
    public async Task Keeping_own_username_is_allowed()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);

        var result = await Handler(user.Id).Handle(
            new UpdateCurrentUserCommand("Ana", "Horvat", user.Username), CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Username_of_another_user_returns_conflict()
    {
        var user = TestUsers.Student();
        var other = TestUsers.Student("iva@algebra.hr", "iva", "0036599999");
        await _context.SeedAsync(user, other);

        var result = await Handler(user.Id).Handle(
            new UpdateCurrentUserCommand("Ana", "Anić", "iva"), CancellationToken.None);

        Assert.Equal(AuthErrors.UsernameTaken, result.Error);
    }

    [Fact]
    public async Task Not_authenticated_returns_error()
    {
        var result = await Handler(null).Handle(
            new UpdateCurrentUserCommand("Ana", "Anić", "ana"), CancellationToken.None);

        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
    }

    [Fact]
    public async Task Unknown_user_returns_not_found()
    {
        var result = await Handler(Guid.NewGuid()).Handle(
            new UpdateCurrentUserCommand("Ana", "Anić", "ana"), CancellationToken.None);

        Assert.Equal(UserErrors.NotFound, result.Error);
    }

    public void Dispose() => _context.Dispose();
}
