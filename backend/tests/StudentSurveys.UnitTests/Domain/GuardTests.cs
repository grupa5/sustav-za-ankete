using StudentSurveys.Core.Common;
using StudentSurveys.Core.Enums;
using StudentSurveys.Core.Exceptions;

namespace StudentSurveys.UnitTests.Domain;

public class GuardTests
{
    [Fact]
    public void NotEmpty_trims_value()
    {
        Assert.Equal("abc", Guard.NotEmpty("  abc  ", "Name"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NotEmpty_throws_for_missing_value(string? value)
    {
        var exception = Assert.Throws<DomainException>(() => Guard.NotEmpty(value, "Name"));
        Assert.Contains("Name", exception.Message);
    }

    [Theory]
    [InlineData("ab", false)]
    [InlineData("abc", true)]
    [InlineData("abcde", true)]
    [InlineData("abcdef", false)]
    public void Length_checks_bounds(string value, bool isValid)
    {
        if (isValid)
        {
            Assert.Equal(value, Guard.Length(value, 3, 5, "Name"));
        }
        else
        {
            Assert.Throws<DomainException>(() => Guard.Length(value, 3, 5, "Name"));
        }
    }

    [Fact]
    public void Matches_throws_when_pattern_does_not_match()
    {
        Assert.Throws<DomainException>(() => Guard.Matches("12a", "^[0-9]+$", "Number"));
    }

    [Fact]
    public void Defined_throws_for_unknown_enum_value()
    {
        Assert.Throws<DomainException>(() => Guard.Defined((UserRole)42, "Role"));
    }
}
