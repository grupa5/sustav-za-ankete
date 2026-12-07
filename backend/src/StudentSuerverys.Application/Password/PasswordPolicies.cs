using StudentSurveys.Core.Constants;

namespace StudentSuerverys.Application.Password;

public static class PasswordPolicies
{
    public static bool IsLongEnough(string newPassword) =>
        newPassword.Length >= UserRules.PasswordMinLength;

    public static bool IsDifferentFromCurrent(string currentPassword, string newPassword) =>
        !string.Equals(newPassword, currentPassword, StringComparison.Ordinal);
}
