using StudentSuerverys.Application.Auth.Commands.Login;
using StudentSuerverys.Application.Auth.Commands.Logout;
using StudentSuerverys.Application.Auth.Commands.Register;
using StudentSuerverys.Application.Password.Commands.ChangePassword;
using StudentSuerverys.Application.Surveys.Commands.CreateSurvey;
using StudentSuerverys.Application.Users.Commands.ChangeUserRole;
using StudentSuerverys.Application.Users.Commands.UpdateCurrentUser;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Enums;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.AuditLogs;

/// <summary>Each audited action records exactly one readable entry, and only when something actually happened.</summary>
public class AuditedActionsTests : IDisposable
{
    private readonly HandlerTestContext _context = new();

    private LoginCommandHandler LoginHandler() =>
        new(_context.Db, _context.Passwords, _context.Issuer, _context.Time, _context.Audit);

    private Task<StudentSuerverys.Application.Common.Results.Result<LoginResponse>> Login(string password, string email = "ana.anic@algebra.hr") =>
        LoginHandler().Handle(new LoginCommand(email, password), CancellationToken.None).AsTask();

    [Fact]
    public async Task Registration_is_recorded()
    {
        var handler = new RegisterCommandHandler(_context.Db, _context.Passwords, _context.Audit);

        var result = await handler.Handle(
            new RegisterCommand("ana@algebra.hr", "ana", "secret1", "Ana", "Anić", "0036512345"), CancellationToken.None);

        var entry = Assert.Single(_context.Audit.Entries);
        Assert.Equal(AuditAction.UserRegistered, entry.Action);
        Assert.Equal(result.Value.Id, entry.ActorId);
        Assert.Equal("Ana Anić", entry.ActorName);
        Assert.Equal("ana@algebra.hr", entry.ActorEmail);
    }

    [Fact]
    public async Task Successful_login_is_recorded()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);

        await Login(TestUsers.Password);

        var entry = Assert.Single(_context.Audit.Entries);
        Assert.Equal(AuditAction.LoginSucceeded, entry.Action);
        Assert.Equal(user.Id, entry.ActorId);
    }

    [Fact]
    public async Task Wrong_password_is_recorded()
    {
        await _context.SeedAsync(TestUsers.Student());

        await Login("wrong");

        var entry = Assert.Single(_context.Audit.Entries);
        Assert.Equal(AuditAction.LoginFailed, entry.Action);
        Assert.Equal("Neuspješna prijava – pogrešna lozinka.", entry.Description);
    }

    [Fact]
    public async Task Login_with_unknown_email_is_recorded_with_the_typed_address()
    {
        await Login(TestUsers.Password, email: " Nobody@Algebra.hr ");

        var entry = Assert.Single(_context.Audit.Entries);
        Assert.Equal(AuditAction.LoginFailed, entry.Action);
        Assert.Null(entry.ActorId);
        Assert.Equal("Nepoznat korisnik", entry.ActorName);
        Assert.Equal("nobody@algebra.hr", entry.ActorEmail);
    }

    [Fact]
    public async Task Lockout_is_recorded_once_after_the_last_failed_attempt()
    {
        await _context.SeedAsync(TestUsers.Student());

        for (var i = 0; i < UserRules.MaxFailedLoginAttempts; i++)
        {
            await Login("wrong");
        }

        Assert.Equal(UserRules.MaxFailedLoginAttempts, _context.Audit.Entries.Count(e => e.Action == AuditAction.LoginFailed));
        Assert.Single(_context.Audit.Entries, e => e.Action == AuditAction.AccountLocked);
        Assert.Equal(AuditAction.AccountLocked, _context.Audit.Entries[^1].Action);
    }

    [Fact]
    public async Task Login_to_deactivated_account_is_recorded()
    {
        var user = TestUsers.Student();
        user.Deactivate();
        await _context.SeedAsync(user);

        await Login(TestUsers.Password);

        Assert.Equal(AuditAction.LoginDeniedDeactivated, Assert.Single(_context.Audit.Entries).Action);
    }

    [Fact]
    public async Task Logout_is_recorded_once()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);
        var tokens = (await Login(TestUsers.Password)).Value;
        _context.Db.ChangeTracker.Clear();
        _context.Audit.Entries.Clear();
        var logout = new LogoutCommandHandler(_context.Db, _context.Tokens, _context.Time, _context.Audit);

        await logout.Handle(new LogoutCommand(tokens.RefreshToken), CancellationToken.None);
        await logout.Handle(new LogoutCommand(tokens.RefreshToken), CancellationToken.None);

        var entry = Assert.Single(_context.Audit.Entries);
        Assert.Equal(AuditAction.LoggedOut, entry.Action);
        Assert.Equal(user.Id, entry.ActorId);
        Assert.Equal("Ana Anić", entry.ActorName);
    }

    [Fact]
    public async Task Profile_update_lists_what_changed()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);
        var handler = new UpdateCurrentUserCommandHandler(_context.Db, new FakeCurrentUser(user.Id), _context.Audit);

        await handler.Handle(new UpdateCurrentUserCommand("Ana", "Horvat", "ana.horvat"), CancellationToken.None);

        var entry = Assert.Single(_context.Audit.Entries);
        Assert.Equal(AuditAction.ProfileUpdated, entry.Action);
        Assert.Equal(
            "Ažurirani osobni podaci: korisničko ime (ana.anic → ana.horvat), ime i prezime (Ana Anić → Ana Horvat).",
            entry.Description);
    }

    [Fact]
    public async Task Saving_an_unchanged_profile_is_not_recorded()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);
        var handler = new UpdateCurrentUserCommandHandler(_context.Db, new FakeCurrentUser(user.Id), _context.Audit);

        await handler.Handle(new UpdateCurrentUserCommand("Ana", "Anić", "ana.anic"), CancellationToken.None);

        Assert.Empty(_context.Audit.Entries);
    }

    [Fact]
    public async Task Password_change_is_recorded_without_the_password()
    {
        var user = TestUsers.Student();
        await _context.SeedAsync(user);
        var handler = new ChangePasswordCommandHandler(
            _context.Db, new FakeCurrentUser(user.Id), _context.Passwords, _context.Time, _context.Audit);

        await handler.Handle(new ChangePasswordCommand(TestUsers.Password, "novaLozinka1"), CancellationToken.None);

        var entry = Assert.Single(_context.Audit.Entries);
        Assert.Equal(AuditAction.PasswordChanged, entry.Action);
        Assert.Equal("Promijenjena lozinka.", entry.Description);
        Assert.DoesNotContain("novaLozinka1", entry.Description);
    }

    [Fact]
    public async Task Role_change_records_the_admin_and_the_affected_user()
    {
        var admin = TestUsers.Admin();
        var student = TestUsers.Student();
        await _context.SeedAsync(admin, student);
        var handler = new ChangeUserRoleCommandHandler(_context.Db, new FakeCurrentUser(admin.Id), _context.Audit);

        await handler.Handle(new ChangeUserRoleCommand(student.Id, "StudentAssociationMember"), CancellationToken.None);

        var entry = Assert.Single(_context.Audit.Entries);
        Assert.Equal(AuditAction.UserRoleChanged, entry.Action);
        Assert.Equal(admin.Id, entry.ActorId);
        Assert.Equal("Ad Min", entry.ActorName);
        Assert.Equal(student.Id, entry.TargetId);
        Assert.Equal("Ana Anić", entry.TargetName);
        Assert.Equal("Promijenjena uloga korisnika: Student → Član studentske udruge.", entry.Description);
    }

    [Fact]
    public async Task Setting_the_same_role_is_not_recorded()
    {
        var admin = TestUsers.Admin();
        var student = TestUsers.Student();
        await _context.SeedAsync(admin, student);
        var handler = new ChangeUserRoleCommandHandler(_context.Db, new FakeCurrentUser(admin.Id), _context.Audit);

        await handler.Handle(new ChangeUserRoleCommand(student.Id, "Student"), CancellationToken.None);

        Assert.Empty(_context.Audit.Entries);
    }

    [Fact]
    public async Task Failed_role_change_is_not_recorded()
    {
        var admin = TestUsers.Admin();
        await _context.SeedAsync(admin);
        var handler = new ChangeUserRoleCommandHandler(_context.Db, new FakeCurrentUser(admin.Id), _context.Audit);

        await handler.Handle(new ChangeUserRoleCommand(admin.Id, "Student"), CancellationToken.None);

        Assert.Empty(_context.Audit.Entries);
    }

    [Fact]
    public async Task Survey_creation_is_recorded()
    {
        var organizer = TestUsers.Admin();
        await _context.SeedAsync(organizer);
        var handler = new CreateSurveyCommandHandler(_context.Db, new FakeCurrentUser(organizer.Id), _context.Audit);

        var result = await handler.Handle(TestSurveys.Command(SurveyStatus.Draft), CancellationToken.None);

        var entry = Assert.Single(_context.Audit.Entries);
        Assert.Equal(AuditAction.SurveyCreated, entry.Action);
        Assert.Equal(result.Value.Id, entry.TargetId);
        Assert.Equal("Kreirana anketa „Izbor predstavnika studenata” (nacrt, 4 pitanja).", entry.Description);
    }

    public void Dispose() => _context.Dispose();
}
