using StudentSuerverys.Application.Common.Results;
using StudentSurveys.Core.Constants;

namespace StudentSuerverys.Application.Password;

public static class PasswordErrors
{
    public static readonly Error InvalidCurrentPassword =
        Error.Validation("Password.InvalidCurrentPassword", "Trenutna lozinka nije ispravna.");

    public static readonly Error SameAsCurrent =
        Error.Validation("Password.SameAsCurrent", "Nova lozinka mora se razlikovati od trenutne.");

    public static readonly Error TooShort =
        Error.Validation("Password.TooShort", $"Nova lozinka mora imati najmanje {UserRules.PasswordMinLength} znakova.");
}
