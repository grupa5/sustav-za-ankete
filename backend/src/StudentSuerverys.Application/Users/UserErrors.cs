using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Users;

public static class UserErrors
{
    public static readonly Error NotFound =
        Error.NotFound("User.NotFound", "Korisnik nije pronađen.");
}
