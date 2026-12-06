using StudentSuerverys.Application.Common.Results;
using StudentSurveys.Core.Constants;

namespace StudentSuerverys.Application.Password.Rules;

// SOLID – S (Single Responsibility): klasa provjerava samo minimalnu duljinu nove lozinke; mijenja se jedino ako se promijeni to pravilo.
// SOLID – L (Liskov Substitution): kao i svako IPasswordRule, vraća null ili Error i nikad ne baca iznimku.
public sealed class MinimumLengthRule : IPasswordRule
{
    public Error? Check(PasswordChangeContext context) =>
        context.NewPassword.Length < UserRules.PasswordMinLength
            ? PasswordErrors.TooShort
            : null;
}
