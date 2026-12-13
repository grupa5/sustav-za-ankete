using System.Security.Cryptography;
using StudentSurveys.Core.Constants;

namespace StudentSuerverys.Application.Users.Import;

public static class TemporaryPassword
{
    private const string Characters = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static string Generate() =>
        RandomNumberGenerator.GetString(Characters, UserImportRules.TemporaryPasswordLength);
}
