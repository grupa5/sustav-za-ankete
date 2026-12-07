using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Password.Rules;

public sealed class NotSameAsCurrentRule : IPasswordRule
{
    public Error? Check(PasswordChangeContext context) =>
        string.Equals(context.NewPassword, context.CurrentPassword, StringComparison.Ordinal)
            ? PasswordErrors.SameAsCurrent
            : null;
}
