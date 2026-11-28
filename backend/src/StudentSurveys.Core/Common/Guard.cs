using System.Text.RegularExpressions;
using StudentSurveys.Core.Exceptions;

namespace StudentSurveys.Core.Common;

public static class Guard
{
    public static string NotEmpty(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{name} must not be empty.");
        }

        return value.Trim();
    }

    public static string Length(string? value, int min, int max, string name)
    {
        var trimmed = NotEmpty(value, name);

        if (trimmed.Length < min || trimmed.Length > max)
        {
            throw new DomainException($"{name} must be between {min} and {max} characters long.");
        }

        return trimmed;
    }

    public static string MaxLength(string? value, int max, string name) => Length(value, 1, max, name);

    public static string Matches(string? value, string pattern, string name)
    {
        var trimmed = NotEmpty(value, name);

        if (!Regex.IsMatch(trimmed, pattern))
        {
            throw new DomainException($"{name} has an invalid format.");
        }

        return trimmed;
    }

    public static Guid NotEmpty(Guid value, string name)
    {
        if (value == Guid.Empty)
        {
            throw new DomainException($"{name} must not be empty.");
        }

        return value;
    }

    public static TEnum Defined<TEnum>(TEnum value, string name) where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new DomainException($"{name} has an unknown value '{value}'.");
        }

        return value;
    }
}
