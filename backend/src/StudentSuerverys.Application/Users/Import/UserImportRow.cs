using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Users.Import;

public sealed record UserImportRow(
    int LineNumber,
    string Email,
    string FirstName,
    string LastName,
    string? Jmbag,
    UserRole? Role,
    string RoleText);
