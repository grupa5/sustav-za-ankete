using StudentSuerverys.Application.Password;
using StudentSuerverys.Application.Password.Rules;
using StudentSurveys.Core.Constants;

namespace StudentSurveys.UnitTests.Application.Password;

public class PasswordRuleTests
{
    private static PasswordChangeContext Context(string newPassword, string currentPassword = "secret1") =>
        new(currentPassword, newPassword, "ana.anic");

    [Fact]
    public void Minimum_length_rejects_password_shorter_than_minimum()
    {
        var error = new MinimumLengthRule().Check(Context(new string('a', UserRules.PasswordMinLength - 1)));

        Assert.Equal(PasswordErrors.TooShort, error);
    }

    [Fact]
    public void Minimum_length_accepts_password_of_exactly_minimum_length()
    {
        Assert.Null(new MinimumLengthRule().Check(Context(new string('a', UserRules.PasswordMinLength))));
    }

    [Fact]
    public void Not_same_as_current_rejects_identical_password()
    {
        Assert.Equal(PasswordErrors.SameAsCurrent, new NotSameAsCurrentRule().Check(Context("secret1", "secret1")));
    }

    [Fact]
    public void Not_same_as_current_accepts_different_password()
    {
        Assert.Null(new NotSameAsCurrentRule().Check(Context("secret2", "secret1")));
    }

    [Fact]
    public void Not_same_as_current_is_case_sensitive()
    {
        Assert.Null(new NotSameAsCurrentRule().Check(Context("Secret1", "secret1")));
    }
}

// L: every IPasswordRule keeps the same contract, so the handler can treat them all alike.
public class PasswordRuleContractTests
{
    public static TheoryData<IPasswordRule> AllRules() =>
    [
        new MinimumLengthRule(),
        new NotSameAsCurrentRule(),
    ];

    public static IEnumerable<PasswordChangeContext> AwkwardContexts() =>
    [
        new("", "", ""),
        new("secret1", "", "ana"),
        new("", "secret1", "ana"),
        new("secret1", "secret1", "ana"),
        new("secret1", new string('x', 10_000), "ana"),
        new("šifra", "ćevapi čćžšđ 🙂", "ana"),
    ];

    [Theory]
    [MemberData(nameof(AllRules))]
    public void Never_throws(IPasswordRule rule)
    {
        foreach (var context in AwkwardContexts())
        {
            Assert.Null(Record.Exception(() => rule.Check(context)));
        }
    }

    [Theory]
    [MemberData(nameof(AllRules))]
    public void Reports_errors_with_a_password_code_and_message(IPasswordRule rule)
    {
        foreach (var error in AwkwardContexts().Select(rule.Check).OfType<StudentSuerverys.Application.Common.Results.Error>())
        {
            Assert.StartsWith("Password.", error.Code);
            Assert.False(string.IsNullOrWhiteSpace(error.Message));
        }
    }

    [Theory]
    [MemberData(nameof(AllRules))]
    public void Gives_the_same_answer_every_time(IPasswordRule rule)
    {
        foreach (var context in AwkwardContexts())
        {
            Assert.Equal(rule.Check(context), rule.Check(context));
        }
    }

    [Theory]
    [MemberData(nameof(AllRules))]
    public void Accepts_a_valid_change(IPasswordRule rule)
    {
        Assert.Null(rule.Check(new PasswordChangeContext("secret1", "novaLozinka1", "ana.anic")));
    }
}
