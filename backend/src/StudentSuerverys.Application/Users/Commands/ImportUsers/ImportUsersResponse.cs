namespace StudentSuerverys.Application.Users.Commands.ImportUsers;

public sealed record ImportUsersResponse(
    int ImportedCount,
    int RejectedCount,
    IReadOnlyList<ImportedUserResponse> Imported,
    IReadOnlyList<RejectedRowResponse> Rejected);

public sealed record ImportedUserResponse(
    int Line,
    Guid Id,
    string Email,
    string Username,
    string FirstName,
    string LastName,
    string Role,
    string TemporaryPassword);

public sealed record RejectedRowResponse(int Line, string Email, string Reason);
