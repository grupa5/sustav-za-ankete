using StudentSurveys.Core.Common;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Enums;
using StudentSurveys.Core.Exceptions;

namespace StudentSurveys.Core.Entities;

public class User : BaseEntity
{
    private const string EmailPattern = @"^[^@\s]+@[^@\s]+$";

    private readonly List<RefreshToken> _refreshTokens = [];

    private User()
    {
    }

    public string Email { get; private set; } = string.Empty;

    public string Username { get; private set; } = string.Empty;

    public string FirstName { get; private set; } = string.Empty;

    public string LastName { get; private set; } = string.Empty;

    public string? Jmbag { get; private set; }

    public string PasswordHash { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    public bool IsActive { get; private set; }

    public int FailedLoginAttempts { get; private set; }

    public DateTime? LockoutEndsAt { get; private set; }

    public DateTime? LastLoginAt { get; private set; }

    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

    public static User CreateStudent(
        string email,
        string username,
        string firstName,
        string lastName,
        string jmbag,
        string passwordHash) =>
        Create(email, username, firstName, lastName, jmbag, passwordHash, UserRole.Student);

    public static User Create(
        string email,
        string username,
        string firstName,
        string lastName,
        string? jmbag,
        string passwordHash,
        UserRole role)
    {
        var user = new User
        {
            Email = NormalizeEmail(email),
            Jmbag = NormalizeJmbag(jmbag),
            IsActive = true,
        };

        user.ChangeUsername(username);
        user.ChangeName(firstName, lastName);
        user.ChangePasswordHash(passwordHash);
        user.ChangeRole(role);

        return user;
    }

    public static string NormalizeEmail(string? email)
    {
        var trimmed = Guard.MaxLength(email, UserRules.EmailMaxLength, nameof(Email));
        Guard.Matches(trimmed, EmailPattern, nameof(Email));
        return trimmed.ToLowerInvariant();
    }

    public void ChangeUsername(string username)
    {
        var trimmed = Guard.Length(username, UserRules.UsernameMinLength, UserRules.UsernameMaxLength, nameof(Username));
        Username = Guard.Matches(trimmed, UserRules.UsernamePattern, nameof(Username));
    }

    public void ChangeName(string firstName, string lastName)
    {
        FirstName = Guard.MaxLength(firstName, UserRules.NameMaxLength, nameof(FirstName));
        LastName = Guard.MaxLength(lastName, UserRules.NameMaxLength, nameof(LastName));
    }

    public void ChangePasswordHash(string passwordHash)
    {
        PasswordHash = Guard.NotEmpty(passwordHash, nameof(PasswordHash));
    }

    public void ChangeRole(UserRole role)
    {
        Guard.Defined(role, nameof(Role));

        if (role != UserRole.Admin && Jmbag is null)
        {
            throw new DomainException($"A user with the role {role} must have a JMBAG.");
        }

        Role = role;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public void Activate()
    {
        IsActive = true;
        FailedLoginAttempts = 0;
        LockoutEndsAt = null;
    }

    public bool IsLockedOut(DateTime utcNow) => LockoutEndsAt is not null && LockoutEndsAt > utcNow;

    public void RegisterFailedLogin(DateTime utcNow)
    {
        FailedLoginAttempts++;

        if (FailedLoginAttempts >= UserRules.MaxFailedLoginAttempts)
        {
            LockoutEndsAt = utcNow.Add(UserRules.LockoutDuration);
            FailedLoginAttempts = 0;
        }
    }

    public void RegisterSuccessfulLogin(DateTime utcNow)
    {
        if (!IsActive)
        {
            throw new DomainException("A deactivated user cannot log in.");
        }

        if (IsLockedOut(utcNow))
        {
            throw new DomainException("A locked out user cannot log in.");
        }

        FailedLoginAttempts = 0;
        LockoutEndsAt = null;
        LastLoginAt = utcNow;
    }

    private static string? NormalizeJmbag(string? jmbag) =>
        string.IsNullOrWhiteSpace(jmbag)
            ? null
            : Guard.Matches(jmbag, UserRules.JmbagPattern, nameof(Jmbag));
}
