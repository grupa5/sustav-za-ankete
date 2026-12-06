using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Password.Rules;

// SOLID – S (Single Responsibility): klasa provjerava samo da se nova lozinka razlikuje od trenutne; mijenja se jedino ako se promijeni to pravilo.
// SOLID – L (Liskov Substitution): kao i svako IPasswordRule, vraća null ili Error i nikad ne baca iznimku.
public sealed class NotSameAsCurrentRule : IPasswordRule
{
    public Error? Check(PasswordChangeContext context) =>
        string.Equals(context.NewPassword, context.CurrentPassword, StringComparison.Ordinal)
            ? PasswordErrors.SameAsCurrent
            : null;
}
