using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;
using StudentSurveys.Core.Exceptions;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Domain;

public class UserTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void CreateStudent_sets_student_role_active_and_normalized_values()
    {
        var user = User.CreateStudent("  Ana.Anic@ALGEBRA.hr ", " ana.anic ", " Ana ", " Anić ", " 0036512345 ", "hash");

        Assert.Equal("ana.anic@algebra.hr", user.Email);
        Assert.Equal("ana.anic", user.Username);
        Assert.Equal("Ana", user.FirstName);
        Assert.Equal("Anić", user.LastName);
        Assert.Equal("0036512345", user.Jmbag);
        Assert.Equal("hash", user.PasswordHash);
        Assert.Equal(UserRole.Student, user.Role);
        Assert.True(user.IsActive);
        Assert.NotEqual(Guid.Empty, user.Id);
    }

    [Theory]
    [InlineData("", "ana.anic", "0036512345", "hash")]
    [InlineData("not-an-email", "ana.anic", "0036512345", "hash")]
    [InlineData("ana@algebra.hr", "an", "0036512345", "hash")]
    [InlineData("ana@algebra.hr", "ana anic", "0036512345", "hash")]
    [InlineData("ana@algebra.hr", "ana.anic", "12345", "hash")]
    [InlineData("ana@algebra.hr", "ana.anic", "00365123AB", "hash")]
    [InlineData("ana@algebra.hr", "ana.anic", "0036512345", "")]
    public void CreateStudent_with_invalid_data_throws(string email, string username, string jmbag, string passwordHash)
    {
        Assert.Throws<DomainException>(() =>
            User.CreateStudent(email, username, "Ana", "Anić", jmbag, passwordHash));
    }

    [Fact]
    public void Create_admin_without_jmbag_is_allowed()
    {
        var admin = TestUsers.Admin();

        Assert.Equal(UserRole.Admin, admin.Role);
        Assert.Null(admin.Jmbag);
    }

    [Theory]
    [InlineData(UserRole.Student)]
    [InlineData(UserRole.StudentAssociationMember)]
    public void Non_admin_role_requires_jmbag(UserRole role)
    {
        Assert.Throws<DomainException>(() =>
            User.Create("x@algebra.hr", "xuser", "X", "Y", null, "hash", role));
    }

    [Fact]
    public void ChangeRole_to_non_admin_without_jmbag_throws()
    {
        var admin = TestUsers.Admin();

        Assert.Throws<DomainException>(() => admin.ChangeRole(UserRole.Student));
        Assert.Equal(UserRole.Admin, admin.Role);
    }

    [Fact]
    public void ChangeRole_with_unknown_value_throws()
    {
        var user = TestUsers.Student();

        Assert.Throws<DomainException>(() => user.ChangeRole((UserRole)99));
    }

    [Fact]
    public void Account_is_locked_after_max_failed_logins()
    {
        var user = TestUsers.Student();

        for (var i = 0; i < UserRules.MaxFailedLoginAttempts - 1; i++)
        {
            user.RegisterFailedLogin(Now);
        }

        Assert.False(user.IsLockedOut(Now));

        user.RegisterFailedLogin(Now);

        Assert.True(user.IsLockedOut(Now));
        Assert.Equal(Now.Add(UserRules.LockoutDuration), user.LockoutEndsAt);
        Assert.Equal(0, user.FailedLoginAttempts);
    }

    [Fact]
    public void Lockout_expires_after_lockout_duration()
    {
        var user = TestUsers.Student();
        for (var i = 0; i < UserRules.MaxFailedLoginAttempts; i++)
        {
            user.RegisterFailedLogin(Now);
        }

        Assert.False(user.IsLockedOut(Now.Add(UserRules.LockoutDuration)));
    }

    [Fact]
    public void RegisterSuccessfulLogin_resets_failed_attempts_and_sets_last_login()
    {
        var user = TestUsers.Student();
        user.RegisterFailedLogin(Now);
        user.RegisterFailedLogin(Now);

        user.RegisterSuccessfulLogin(Now);

        Assert.Equal(0, user.FailedLoginAttempts);
        Assert.Equal(Now, user.LastLoginAt);
    }

    [Fact]
    public void RegisterSuccessfulLogin_for_deactivated_user_throws()
    {
        var user = TestUsers.Student();
        user.Deactivate();

        Assert.Throws<DomainException>(() => user.RegisterSuccessfulLogin(Now));
    }

    [Fact]
    public void RegisterSuccessfulLogin_for_locked_user_throws()
    {
        var user = TestUsers.Student();
        for (var i = 0; i < UserRules.MaxFailedLoginAttempts; i++)
        {
            user.RegisterFailedLogin(Now);
        }

        Assert.Throws<DomainException>(() => user.RegisterSuccessfulLogin(Now));
    }

    [Fact]
    public void Activate_clears_lockout()
    {
        var user = TestUsers.Student();
        for (var i = 0; i < UserRules.MaxFailedLoginAttempts; i++)
        {
            user.RegisterFailedLogin(Now);
        }
        user.Deactivate();

        user.Activate();

        Assert.True(user.IsActive);
        Assert.False(user.IsLockedOut(Now));
    }

    [Fact]
    public void ChangeName_with_empty_value_throws()
    {
        var user = TestUsers.Student();

        Assert.Throws<DomainException>(() => user.ChangeName(" ", "Anić"));
    }

    [Fact]
    public void ChangeUsername_trims_value()
    {
        var user = TestUsers.Student();

        user.ChangeUsername("  ana.nova ");

        Assert.Equal("ana.nova", user.Username);
    }

    [Theory]
    [InlineData("")]
    [InlineData("an")]
    [InlineData("ana anic")]
    public void ChangeUsername_with_invalid_value_throws(string username)
    {
        var user = TestUsers.Student();

        Assert.Throws<DomainException>(() => user.ChangeUsername(username));
    }
}
