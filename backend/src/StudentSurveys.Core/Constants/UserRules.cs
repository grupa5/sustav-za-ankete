namespace StudentSurveys.Core.Constants;

public static class UserRules
{
    public const int EmailMaxLength = 256;

    public const int UsernameMinLength = 3;
    public const int UsernameMaxLength = 50;
    public const string UsernamePattern = "^[a-zA-Z0-9._-]+$";

    public const int NameMaxLength = 100;

    public const int JmbagLength = 10;
    public const string JmbagPattern = "^[0-9]{10}$";

    public const int PasswordMinLength = 5;
    public const int PasswordMaxLength = 128;

    public const int MaxFailedLoginAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
}
