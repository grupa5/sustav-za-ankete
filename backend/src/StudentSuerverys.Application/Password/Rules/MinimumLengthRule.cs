using StudentSuerverys.Application.Common.Results;
using StudentSurveys.Core.Constants;

namespace StudentSuerverys.Application.Password.Rules;

public static class MinimumLengthRule
{
    public static Error? Check(string newPassword) =>
        newPassword.Length < UserRules.PasswordMinLength
            ? PasswordErrors.TooShort
            : null;
}
