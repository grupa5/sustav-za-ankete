namespace StudentSuerverys.Application.Users.Import;

public interface IUserImportObserver
{
    ValueTask UserImportedAsync(ImportedUser user);

    ValueTask RowRejectedAsync(RejectedUserRow row);
}
