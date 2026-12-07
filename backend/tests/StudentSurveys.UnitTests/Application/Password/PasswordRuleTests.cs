using StudentSuerverys.Application.Password;
using StudentSuerverys.Application.Password.Rules;
using StudentSurveys.Core.Constants;

namespace StudentSurveys.UnitTests.Application.Password;

public class PasswordRuleTests
{
    [Fact]
    public void Minimum_length_rejects_password_shorter_than_minimum()
    {
        Assert.Equal(PasswordErrors.TooShort, MinimumLengthRule.Check(new string('a', UserRules.PasswordMinLength - 1)));
    }

    [Fact]
    public void Minimum_length_accepts_password_of_exactly_minimum_length()
    {
        Assert.Null(MinimumLengthRule.Check(new string('a', UserRules.PasswordMinLength)));
    }

    [Fact]
    public void Not_same_as_current_rejects_identical_password()
    {
        Assert.Equal(PasswordErrors.SameAsCurrent, NotSameAsCurrentRule.Check("secret1", "secret1"));
    }

    [Fact]
    public void Not_same_as_current_accepts_different_password()
    {
        Assert.Null(NotSameAsCurrentRule.Check("secret1", "secret2"));
    }

    [Fact]
    public void Not_same_as_current_is_case_sensitive()
    {
        Assert.Null(NotSameAsCurrentRule.Check("secret1", "Secret1"));
    }
}
