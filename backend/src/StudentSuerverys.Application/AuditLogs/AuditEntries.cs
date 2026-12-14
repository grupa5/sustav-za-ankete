using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.AuditLogs;

public static class AuditEntries
{
    public const string UnknownUserName = "Nepoznat korisnik";

    public static AuditEntry UserRegistered(User user) =>
        ByUser(user, AuditAction.UserRegistered, "Registriran je novi korisnički račun.");

    public static AuditEntry LoginSucceeded(User user) =>
        ByUser(user, AuditAction.LoginSucceeded, "Uspješna prijava u sustav.");

    public static AuditEntry LoginFailed(User user) =>
        ByUser(user, AuditAction.LoginFailed, "Neuspješna prijava – pogrešna lozinka.");

    public static AuditEntry LoginFailedUnknownEmail(string email) =>
        new(AuditAction.LoginFailed, null, UnknownUserName, email,
            "Neuspješna prijava – ne postoji račun s ovom e-mail adresom.");

    public static AuditEntry AccountLocked(User user) =>
        ByUser(user, AuditAction.AccountLocked,
            "Račun je privremeno zaključan zbog previše neuspjelih pokušaja prijave.");

    public static AuditEntry LoginDeniedDeactivated(User user) =>
        ByUser(user, AuditAction.LoginDeniedDeactivated, "Prijava je odbijena jer je račun deaktiviran.");

    public static AuditEntry LoggedOut(Guid userId, string name, string email) =>
        new(AuditAction.LoggedOut, userId, name, email, "Odjava iz sustava.");

    public static AuditEntry ProfileUpdated(User user, IReadOnlyList<string> changes) =>
        ByUser(user, AuditAction.ProfileUpdated, $"Ažurirani osobni podaci: {string.Join(", ", changes)}.");

    public static AuditEntry PasswordChanged(User user, int otherSessionsEnded) =>
        ByUser(user, AuditAction.PasswordChanged, otherSessionsEnded switch
        {
            0 => "Promijenjena lozinka.",
            _ => $"Promijenjena lozinka. Završene su ostale aktivne prijave ({otherSessionsEnded}).",
        });

    public static AuditEntry UserRoleChanged(User admin, User target, UserRole from, UserRole to) =>
        new(AuditAction.UserRoleChanged, admin.Id, FullName(admin), admin.Email,
            $"Promijenjena uloga korisnika: {RoleLabel(from)} → {RoleLabel(to)}.",
            target.Id, FullName(target));

    public static AuditEntry UserImported(User admin, User imported) =>
        new(AuditAction.UserImported, admin.Id, FullName(admin), admin.Email,
            $"Uvezen korisnik iz CSV datoteke: {imported.Email} ({RoleLabel(imported.Role)}).",
            imported.Id, FullName(imported));

    public static AuditEntry SurveyCreated(User organizer, Survey survey) =>
        new(AuditAction.SurveyCreated, organizer.Id, FullName(organizer), organizer.Email,
            $"Kreirana anketa „{survey.Title}” ({StatusLabel(survey.Status)}, {QuestionCount(survey.Questions.Count)}).",
            survey.Id, survey.Title);

    public static AuditEntry SurveyUpdated(User organizer, Survey survey) =>
        new(AuditAction.SurveyUpdated, organizer.Id, FullName(organizer), organizer.Email,
            $"Uređena anketa „{survey.Title}” ({StatusLabel(survey.Status)}, {QuestionCount(survey.Questions.Count)}).",
            survey.Id, survey.Title);

    public static AuditEntry SurveyDuplicated(User organizer, Survey source, Survey copy) =>
        new(AuditAction.SurveyDuplicated, organizer.Id, FullName(organizer), organizer.Email,
            $"Duplicirana anketa „{source.Title}” u novi nacrt „{copy.Title}” ({QuestionCount(copy.Questions.Count)}).",
            copy.Id, copy.Title);

    public static string FullName(User user) => FullName(user.FirstName, user.LastName, user.Email);

    public static string FullName(string firstName, string lastName, string fallback)
    {
        var name = $"{firstName} {lastName}".Trim();
        return name.Length > 0 ? name : fallback;
    }

    public static string RoleLabel(UserRole role) => role switch
    {
        UserRole.Student => "Student",
        UserRole.StudentAssociationMember => "Član studentske udruge",
        UserRole.Admin => "Administrator",
        _ => role.ToString(),
    };

    private static string StatusLabel(SurveyStatus status) => status switch
    {
        SurveyStatus.Draft => "nacrt",
        SurveyStatus.Template => "predložak",
        SurveyStatus.Active => "aktivna",
        _ => status.ToString(),
    };

    private static string QuestionCount(int count)
    {
        var lastTwo = count % 100;
        var last = count % 10;
        var word = last == 1 && lastTwo != 11 ? "pitanje" : "pitanja";
        return $"{count} {word}";
    }

    private static AuditEntry ByUser(User user, AuditAction action, string description) =>
        new(action, user.Id, FullName(user), user.Email, description);
}
