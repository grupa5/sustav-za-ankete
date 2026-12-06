using StudentSuerverys.Application.Password.Commands.ChangePassword;
using StudentSurveys.Core.Constants;

namespace StudentSurveys.UnitTests.Application.Password;

public class ChangePasswordCommandValidatorTests
{
    private readonly ChangePasswordCommandValidator _validator = new();

    private static ChangePasswordCommand ValidCommand() => new("secret1", "novaLozinka1");

    [Fact]
    public void Valid_command_passes()
    {
        Assert.True(_validator.Validate(ValidCommand()).IsValid);
    }

    [Fact]
    public void Empty_current_password_fails()
    {
        AssertFailsOn(ValidCommand() with { CurrentPassword = "" }, nameof(ChangePasswordCommand.CurrentPassword));
    }

    [Fact]
    public void Empty_new_password_fails()
    {
        AssertFailsOn(ValidCommand() with { NewPassword = "" }, nameof(ChangePasswordCommand.NewPassword));
    }

    [Fact]
    public void Too_long_new_password_fails()
    {
        AssertFailsOn(
            ValidCommand() with { NewPassword = new string('a', UserRules.PasswordMaxLength + 1) },
            nameof(ChangePasswordCommand.NewPassword));
    }

    [Fact]
    public void Too_long_current_password_fails()
    {
        AssertFailsOn(
            ValidCommand() with { CurrentPassword = new string('a', UserRules.PasswordMaxLength + 1) },
            nameof(ChangePasswordCommand.CurrentPassword));
    }

    [Fact]
    public void New_password_of_maximum_length_passes()
    {
        Assert.True(_validator.Validate(ValidCommand() with { NewPassword = new string('a', UserRules.PasswordMaxLength) }).IsValid);
    }

    private void AssertFailsOn(ChangePasswordCommand command, string property)
    {
        var result = _validator.Validate(command);

        Assert.Contains(result.Errors, e => e.PropertyName == property);
    }
}
