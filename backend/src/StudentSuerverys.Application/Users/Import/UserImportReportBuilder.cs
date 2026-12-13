using StudentSuerverys.Application.Users.Commands.ImportUsers;

namespace StudentSuerverys.Application.Users.Import;

public sealed class UserImportReportBuilder : IUserImportObserver
{
    private readonly List<ImportedUserResponse> _imported = [];
    private readonly List<RejectedRowResponse> _rejected = [];

    public UserImportReportBuilder AddImported(ImportedUser imported)
    {
        var user = imported.User;
        _imported.Add(new ImportedUserResponse(
            imported.LineNumber,
            user.Id,
            user.Email,
            user.Username,
            user.FirstName,
            user.LastName,
            user.Role.ToString(),
            imported.TemporaryPassword));
        return this;
    }

    public UserImportReportBuilder AddRejected(RejectedUserRow row)
    {
        _rejected.Add(new RejectedRowResponse(row.LineNumber, row.Email, row.Reason));
        return this;
    }

    public ImportUsersResponse Build() => new(
        _imported.Count,
        _rejected.Count,
        _imported.OrderBy(u => u.Line).ToList(),
        _rejected.OrderBy(r => r.Line).ToList());

    public ValueTask UserImportedAsync(ImportedUser user)
    {
        AddImported(user);
        return ValueTask.CompletedTask;
    }

    public ValueTask RowRejectedAsync(RejectedUserRow row)
    {
        AddRejected(row);
        return ValueTask.CompletedTask;
    }
}
