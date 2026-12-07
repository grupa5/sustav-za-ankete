using StudentSuerverys.Application.Password;
using StudentSurveys.Core.Constants;

namespace StudentSurveys.UnitTests.Application.Password;

public class PasswordPoliciesTests
{
    [Fact]
    public void Password_shorter_than_minimum_is_not_long_enough()
    {
        Assert.False(PasswordPolicies.IsLongEnough(new string('a', UserRules.PasswordMinLength - 1)));
    }

    [Fact]
    public void Password_of_exactly_minimum_length_is_long_enough()
    {
        Assert.True(PasswordPolicies.IsLongEnough(new string('a', UserRules.PasswordMinLength)));
    }

    [Fact]
    public void Identical_password_is_not_different_from_current()
    {
        Assert.False(PasswordPolicies.IsDifferentFromCurrent("secret1", "secret1"));
    }

    [Fact]
    public void Other_password_is_different_from_current()
    {
        Assert.True(PasswordPolicies.IsDifferentFromCurrent("secret1", "secret2"));
    }

    [Fact]
    public void Comparison_is_case_sensitive()
    {
        Assert.True(PasswordPolicies.IsDifferentFromCurrent("secret1", "Secret1"));
    }
}
