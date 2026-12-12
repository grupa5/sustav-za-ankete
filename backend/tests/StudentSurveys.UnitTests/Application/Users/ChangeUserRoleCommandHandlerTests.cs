using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Users;
using StudentSuerverys.Application.Users.Commands.ChangeUserRole;
using StudentSurveys.Core.Enums;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.Users;

public class ChangeUserRoleCommandHandlerTests : IDisposable
{
    private readonly HandlerTestContext _context = new();

    private ChangeUserRoleCommandHandler Handler(Guid? currentUserId) =>
        new(_context.Db, new FakeCurrentUser(currentUserId), _context.Audit);

    [Theory]
    [InlineData(UserRole.StudentAssociationMember)]
    [InlineData(UserRole.Admin)]
    public async Task Admin_changes_role_of_another_user(UserRole role)
    {
        var admin = TestUsers.Admin();
        var student = TestUsers.Student();
        await _context.SeedAsync(admin, student);

        var result = await Handler(admin.Id).Handle(new ChangeUserRoleCommand(student.Id, role.ToString()), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(role.ToString(), result.Value.Role);
        Assert.Equal(role, _context.Db.Users.Single(u => u.Id == student.Id).Role);
    }

    [Fact]
    public async Task Cannot_change_own_role()
    {
        var admin = TestUsers.Admin();
        await _context.SeedAsync(admin);

        var result = await Handler(admin.Id).Handle(new ChangeUserRoleCommand(admin.Id, "Student"), CancellationToken.None);

        Assert.Equal(UserErrors.CannotChangeOwnRole, result.Error);
    }

    [Fact]
    public async Task User_without_jmbag_can_only_be_admin()
    {
        var admin = TestUsers.Admin();
        var otherAdmin = TestUsers.Admin("admin2@algebra.hr", "admin2");
        await _context.SeedAsync(admin, otherAdmin);

        var result = await Handler(admin.Id).Handle(new ChangeUserRoleCommand(otherAdmin.Id, "Student"), CancellationToken.None);

        Assert.Equal(UserErrors.JmbagRequiredForRole, result.Error);
        Assert.Equal(UserRole.Admin, _context.Db.Users.Single(u => u.Id == otherAdmin.Id).Role);
    }

    [Fact]
    public async Task Unknown_user_returns_not_found()
    {
        var admin = TestUsers.Admin();
        await _context.SeedAsync(admin);

        var result = await Handler(admin.Id).Handle(new ChangeUserRoleCommand(Guid.NewGuid(), "Student"), CancellationToken.None);

        Assert.Equal(UserErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task Not_authenticated_returns_error()
    {
        var result = await Handler(null).Handle(new ChangeUserRoleCommand(Guid.NewGuid(), "Student"), CancellationToken.None);

        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
    }

    public void Dispose() => _context.Dispose();
}
