using StudentSuerverys.Application.Common.Interfaces;

namespace StudentSurveys.UnitTests.TestSupport;

public sealed class FakePasswordService : IPasswordService
{
    public const string Prefix = "hashed:";

    public string HashPassword(string password) => Prefix + password;

    public PasswordCheckResult VerifyPassword(string passwordHash, string password) =>
        passwordHash == Prefix + password ? PasswordCheckResult.Success : PasswordCheckResult.Failed;
}
