using StudentSurveys.Core.Entities;

namespace StudentSuerverys.Application.Users.Import;

public sealed record ImportedUser(int LineNumber, User User, string TemporaryPassword);

public sealed record RejectedUserRow(int LineNumber, string Email, string Reason);
