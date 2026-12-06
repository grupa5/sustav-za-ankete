using StudentSuerverys.Application.Users.Commands.UpdateCurrentUser;

namespace StudentSurveys.UnitTests.Application.Users;

public class UpdateCurrentUserCommandValidatorTests
{
    private readonly UpdateCurrentUserCommandValidator _validator = new();

    private static UpdateCurrentUserCommand ValidCommand() => new("Ana", "Anić", "ana.anic");

    [Fact]
    public void Valid_command_passes()
    {
        Assert.True(_validator.Validate(ValidCommand()).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("an")]
    [InlineData("ana anic")]
    [InlineData("ana@anic")]
    public void Invalid_username_fails(string username)
    {
        AssertFailsOn(ValidCommand() with { Username = username }, nameof(UpdateCurrentUserCommand.Username));
    }

    [Fact]
    public void Empty_first_name_fails()
    {
        AssertFailsOn(ValidCommand() with { FirstName = "" }, nameof(UpdateCurrentUserCommand.FirstName));
    }

    [Fact]
    public void Too_long_last_name_fails()
    {
        AssertFailsOn(ValidCommand() with { LastName = new string('a', 101) }, nameof(UpdateCurrentUserCommand.LastName));
    }

    private void AssertFailsOn(UpdateCurrentUserCommand command, string property)
    {
        var result = _validator.Validate(command);

        Assert.Contains(result.Errors, e => e.PropertyName == property);
    }
}
