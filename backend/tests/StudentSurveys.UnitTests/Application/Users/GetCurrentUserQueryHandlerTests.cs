using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Users;
using StudentSuerverys.Application.Users.Queries.GetCurrentUser;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.Users;

public class GetCurrentUserQueryHandlerTests : IDisposable
{
    private readonly HandlerTestContext _context = new();

    private GetCurrentUserQueryHandler Handler(Guid? userId) =>
        new(_context.Db, new FakeCurrentUser(userId), new FakePermissionService());

    [Fact]
    public async Task Returns_user_and_permissions_of_role()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);

        var result = await Handler(user.Id).Handle(new GetCurrentUserQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(user.Email, result.Value.User.Email);
        Assert.Equal(["permission-for-Student"], result.Value.Permissions);
    }

    [Fact]
    public async Task Not_authenticated_returns_error()
    {
        var result = await Handler(null).Handle(new GetCurrentUserQuery(), CancellationToken.None);

        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
    }

    [Fact]
    public async Task Unknown_user_returns_not_found()
    {
        var result = await Handler(Guid.NewGuid()).Handle(new GetCurrentUserQuery(), CancellationToken.None);

        Assert.Equal(UserErrors.NotFound, result.Error);
    }

    public void Dispose() => _context.Dispose();
}
