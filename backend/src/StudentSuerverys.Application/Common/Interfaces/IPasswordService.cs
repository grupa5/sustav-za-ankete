namespace StudentSuerverys.Application.Common.Interfaces;

public interface IPasswordService
{
    string HashPassword(string password);

    PasswordCheckResult VerifyPassword(string passwordHash, string password);
}

public enum PasswordCheckResult
{
    Failed,
    Success,
    SuccessRehashNeeded,
}
