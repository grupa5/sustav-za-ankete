using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Users.Import;

public interface IUserImportReader
{
    Result<IReadOnlyList<UserImportRow>> Read(string content);
}
