using StudentSuerverys.Application.Auth.Commands.Register;

namespace StudentSurveys.UnitTests.Application.Auth;

public class RegisterCommandValidatorTests
{
    private readonly RegisterCommandValidator _validator = new();

    private static RegisterCommand ValidCommand() =>
        new("ana.anic@algebra.hr", "ana.anic", "secret1", "Ana", "Anić", "0036512345");

    [Fact]
    public void Valid_command_passes()
    {
        Assert.True(_validator.Validate(ValidCommand()).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ana")]
    [InlineData("ana@")]
    [InlineData("ana@algebra")]
    [InlineData("Ana <ana@algebra.hr>")]
    public void Invalid_email_fails(string email)
    {
        AssertFailsOn(ValidCommand() with { Email = email }, nameof(RegisterCommand.Email));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1234")]
    public void Password_shorter_than_5_characters_fails(string password)
    {
        AssertFailsOn(ValidCommand() with { Password = password }, nameof(RegisterCommand.Password));
    }

    [Fact]
    public void Password_with_5_characters_passes()
    {
        Assert.True(_validator.Validate(ValidCommand() with { Password = "12345" }).IsValid);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("ana anic")]
    [InlineData("ana@anic")]
    public void Invalid_username_fails(string username)
    {
        AssertFailsOn(ValidCommand() with { Username = username }, nameof(RegisterCommand.Username));
    }

    [Theory]
    [InlineData("")]
    [InlineData("123456789")]
    [InlineData("12345678901")]
    [InlineData("00365123AB")]
    public void Invalid_jmbag_fails(string jmbag)
    {
        AssertFailsOn(ValidCommand() with { Jmbag = jmbag }, nameof(RegisterCommand.Jmbag));
    }

    [Fact]
    public void Empty_names_fail()
    {
        var result = _validator.Validate(ValidCommand() with { FirstName = "", LastName = "" });

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterCommand.FirstName));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterCommand.LastName));
    }

    private void AssertFailsOn(RegisterCommand command, string propertyName)
    {
        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == propertyName);
    }
}
