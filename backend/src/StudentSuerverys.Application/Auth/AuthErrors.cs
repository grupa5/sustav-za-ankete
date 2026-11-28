using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Auth;

public static class AuthErrors
{
    public static readonly Error EmailTaken =
        Error.Conflict("Auth.EmailTaken", "Korisnik s ovim emailom već postoji.");

    public static readonly Error UsernameTaken =
        Error.Conflict("Auth.UsernameTaken", "Korisničko ime je već zauzeto.");

    public static readonly Error JmbagTaken =
        Error.Conflict("Auth.JmbagTaken", "Korisnik s ovim JMBAG-om već postoji.");

    public static readonly Error InvalidCredentials =
        Error.Unauthorized("Auth.InvalidCredentials", "Neispravan email ili lozinka.");

    public static readonly Error AccountDeactivated =
        Error.Forbidden("Auth.AccountDeactivated", "Račun je deaktiviran.");

    public static readonly Error InvalidRefreshToken =
        Error.Unauthorized("Auth.InvalidRefreshToken", "Refresh token nije valjan ili je istekao.");

    public static readonly Error NotAuthenticated =
        Error.Unauthorized("Auth.NotAuthenticated", "Korisnik nije prijavljen.");

    public static Error AccountLocked(DateTime lockoutEndsAt) =>
        Error.Forbidden(
            "Auth.AccountLocked",
            $"Račun je privremeno zaključan zbog previše neuspjelih prijava. Pokušaj ponovno nakon {lockoutEndsAt:yyyy-MM-dd HH:mm} UTC.");
}
