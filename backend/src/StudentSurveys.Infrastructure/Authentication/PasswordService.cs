using Microsoft.AspNetCore.Identity;
using StudentSuerverys.Application.Common.Interfaces;

namespace StudentSurveys.Infrastructure.Authentication;

public sealed class PasswordService : IPasswordService
{
    private static readonly object HashOwner = new();

    private readonly PasswordHasher<object> _hasher = new();

    public string HashPassword(string password) => _hasher.HashPassword(HashOwner, password);

    public PasswordCheckResult VerifyPassword(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(HashOwner, passwordHash, password) switch
        {
            PasswordVerificationResult.Success => PasswordCheckResult.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordCheckResult.SuccessRehashNeeded,
            _ => PasswordCheckResult.Failed,
        };
}
