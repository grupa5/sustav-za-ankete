using StudentSuerverys.Application.Users.Commands.ChangeUserRole;

namespace StudentSurveys.UnitTests.Application.Users;

public class ChangeUserRoleCommandValidatorTests
{
    private readonly ChangeUserRoleCommandValidator _validator = new();

    [Theory]
    [InlineData("Student")]
    [InlineData("StudentAssociationMember")]
    [InlineData("Admin")]
    public void Known_role_passes(string role)
    {
        Assert.True(_validator.Validate(new ChangeUserRoleCommand(Guid.NewGuid(), role)).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("admin")]
    [InlineData("Organizer")]
    [InlineData("1")]
    public void Unknown_role_fails(string role)
    {
        var result = _validator.Validate(new ChangeUserRoleCommand(Guid.NewGuid(), role));

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ChangeUserRoleCommand.Role));
    }

    [Fact]
    public void Empty_user_id_fails()
    {
        var result = _validator.Validate(new ChangeUserRoleCommand(Guid.Empty, "Student"));

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ChangeUserRoleCommand.UserId));
    }
}
