using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Password.Rules;

public static class NotSameAsCurrentRule
{
    public static Error? Check(string currentPassword, string newPassword) =>
        string.Equals(newPassword, currentPassword, StringComparison.Ordinal)
            ? PasswordErrors.SameAsCurrent
            : null;
}
