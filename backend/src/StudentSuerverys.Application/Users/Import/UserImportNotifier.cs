namespace StudentSuerverys.Application.Users.Import;

public sealed class UserImportNotifier
{
    private readonly List<IUserImportObserver> _observers = [];

    public void Subscribe(IUserImportObserver observer) => _observers.Add(observer);

    public async ValueTask UserImportedAsync(ImportedUser user)
    {
        foreach (var observer in _observers)
        {
            await observer.UserImportedAsync(user);
        }
    }

    public async ValueTask RowRejectedAsync(RejectedUserRow row)
    {
        foreach (var observer in _observers)
        {
            await observer.RowRejectedAsync(row);
        }
    }
}
