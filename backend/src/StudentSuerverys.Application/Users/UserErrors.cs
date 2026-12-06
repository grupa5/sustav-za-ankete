using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Users;

public static class UserErrors
{
    public static readonly Error NotFound =
        Error.NotFound("User.NotFound", "Korisnik nije pronađen.");

    public static readonly Error CannotChangeOwnRole =
        Error.Forbidden("User.CannotChangeOwnRole", "Ne možete promijeniti vlastitu ulogu.");

    public static readonly Error JmbagRequiredForRole =
        Error.Validation("User.JmbagRequiredForRole", "Korisnik bez JMBAG-a može imati samo ulogu administratora.");
}
