using System.Net.Mail;
using System.Text.RegularExpressions;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Users.Import;

public static class UserImportRowChecks
{
    public static string? FindProblem(UserImportRow row)
    {
        if (!IsValidEmail(row.Email))
            return "Neispravan email.";

        if (row.FirstName.Length == 0)
            return "Nedostaje ime.";
        if (row.FirstName.Length > UserRules.NameMaxLength)
            return "Ime je predugo.";

        if (row.LastName.Length == 0)
            return "Nedostaje prezime.";
        if (row.LastName.Length > UserRules.NameMaxLength)
            return "Prezime je predugo.";

        if (row.Role is null)
            return row.RoleText.Length == 0
                ? "Nedostaje uloga."
                : $"Nepoznata uloga „{row.RoleText}”. Dopuštene su: Student, Organizator, Administrator.";

        if (row.Jmbag is not null && !Regex.IsMatch(row.Jmbag, UserRules.JmbagPattern))
            return $"JMBAG mora imati točno {UserRules.JmbagLength} znamenki.";

        if (row.Jmbag is null && row.Role != UserRole.Admin)
            return "JMBAG je obavezan za studente i organizatore.";

        return null;
    }

    private static bool IsValidEmail(string email) =>
        email.Length > 0
        && email.Length <= UserRules.EmailMaxLength
        && MailAddress.TryCreate(email, out var address)
        && address.Address == email
        && address.Host.Contains('.');
}
