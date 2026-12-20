using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Users.Commands.ImportUsers;
using StudentSuerverys.Application.Users.Import;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Enums;
using StudentSurveys.Infrastructure.Import;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.Users;

public class ImportUsersCommandHandlerTests : IDisposable
{
    private const string Header = "email,ime,prezime,jmbag,uloga";

    private readonly HandlerTestContext _context = new();

    private ImportUsersCommandHandler Handler(Guid? currentUserId) =>
        new(_context.Db, new FakeCurrentUser(currentUserId), _context.Passwords, new CsvUserImportReader(), _context.Audit);

    private async Task<Guid> SeedAdminAsync()
    {
        var admin = TestUsers.Admin();
        await _context.SeedAsync(admin);
        return admin.Id;
    }

    private async Task<ImportUsersResponse> ImportAsync(params string[] lines)
    {
        var adminId = await SeedAdminAsync();
        var content = string.Join("\n", lines.Prepend(Header));

        var result = await Handler(adminId).Handle(new ImportUsersCommand(content), CancellationToken.None);

        Assert.True(result.IsSuccess);
        return result.Value;
    }

    [Fact]
    public async Task Valid_rows_become_users_with_their_roles()
    {
        var report = await ImportAsync(
            "ana.anic@algebra.hr,Ana,Anić,0036512345,Student",
            "ivo.ivic@algebra.hr,Ivo,Ivić,0036512346,Organizator",
            "petra@algebra.hr,Petra,Perić,,Administrator");

        Assert.Equal(3, report.ImportedCount);
        Assert.Equal(0, report.RejectedCount);
        Assert.Equal(UserRole.StudentAssociationMember, _context.Db.Users.Single(u => u.Email == "ivo.ivic@algebra.hr").Role);
        Assert.Null(_context.Db.Users.Single(u => u.Email == "petra@algebra.hr").Jmbag);
    }

    [Fact]
    public async Task Imported_user_in_the_summary_has_the_data_from_the_file()
    {
        var report = await ImportAsync("Ana.Anic@algebra.hr,Ana,Anić,0036512345,Organizator");

        var imported = Assert.Single(report.Imported);
        var stored = _context.Db.Users.Single(u => u.Email == "ana.anic@algebra.hr");
        Assert.Equal(2, imported.Line);
        Assert.Equal(stored.Id, imported.Id);
        Assert.Equal("ana.anic@algebra.hr", imported.Email);
        Assert.Equal("ana.anic", imported.Username);
        Assert.Equal("Ana", imported.FirstName);
        Assert.Equal("Anić", imported.LastName);
        Assert.Equal("StudentAssociationMember", imported.Role);
    }

    [Fact]
    public async Task Imported_user_can_sign_in_with_the_temporary_password()
    {
        var report = await ImportAsync("ana.anic@algebra.hr,Ana,Anić,0036512345,Student");

        var imported = Assert.Single(report.Imported);
        var stored = _context.Db.Users.Single(u => u.Email == "ana.anic@algebra.hr");
        Assert.Equal(UserImportRules.TemporaryPasswordLength, imported.TemporaryPassword.Length);
        Assert.Equal(PasswordCheckResult.Success, _context.Passwords.VerifyPassword(stored.PasswordHash, imported.TemporaryPassword));
    }

    [Fact]
    public async Task Each_user_gets_a_different_temporary_password()
    {
        var report = await ImportAsync(
            "ana@algebra.hr,Ana,Anić,0036512345,Student",
            "ivo@algebra.hr,Ivo,Ivić,0036512346,Student");

        Assert.Equal(2, report.Imported.Select(u => u.TemporaryPassword).Distinct().Count());
    }

    [Theory]
    [InlineData("ne-email,Ana,Anić,0036512345,Student", "Neispravan email.")]
    [InlineData("ana@algebra.hr,,Anić,0036512345,Student", "Nedostaje ime.")]
    [InlineData("ana@algebra.hr,Ana,,0036512345,Student", "Nedostaje prezime.")]
    [InlineData("ana@algebra.hr,Ana,Anić,0036512345,Profesor", "Nepoznata uloga „Profesor”. Dopuštene su: Student, Organizator, Administrator.")]
    [InlineData("ana@algebra.hr,Ana,Anić,123,Student", "JMBAG mora imati točno 10 znamenki.")]
    [InlineData("ana@algebra.hr,Ana,Anić,,Student", "JMBAG je obavezan za studente i organizatore.")]
    public async Task Invalid_row_is_rejected_with_its_line_and_reason(string line, string reason)
    {
        var report = await ImportAsync(line);

        var rejected = Assert.Single(report.Rejected);
        Assert.Equal(2, rejected.Line);
        Assert.Equal(reason, rejected.Reason);
        Assert.Equal(0, report.ImportedCount);
    }

    [Fact]
    public async Task Good_rows_are_imported_even_when_other_rows_are_rejected()
    {
        var report = await ImportAsync(
            "ana@algebra.hr,Ana,Anić,0036512345,Student",
            "ne-email,Ivo,Ivić,0036512346,Student",
            "petra@algebra.hr,Petra,Perić,0036512347,Student");

        Assert.Equal([2, 4], report.Imported.Select(u => u.Line));
        Assert.Equal(3, Assert.Single(report.Rejected).Line);
        Assert.Equal(3, _context.Db.Users.Count());
    }

    [Fact]
    public async Task Existing_email_is_rejected()
    {
        await _context.SeedAsync(TestUsers.Student(email: "ana@algebra.hr", jmbag: "0036599999"));

        var report = await ImportAsync("ANA@algebra.hr,Ana,Anić,0036512345,Student");

        Assert.Equal("Korisnik s ovim emailom već postoji.", Assert.Single(report.Rejected).Reason);
    }

    [Fact]
    public async Task Existing_jmbag_is_rejected()
    {
        await _context.SeedAsync(TestUsers.Student(email: "netko@algebra.hr", jmbag: "0036512345"));

        var report = await ImportAsync("ana@algebra.hr,Ana,Anić,0036512345,Student");

        Assert.Equal("Korisnik s ovim JMBAG-om već postoji.", Assert.Single(report.Rejected).Reason);
    }

    [Fact]
    public async Task Repeated_email_in_the_file_is_rejected_after_the_first_one()
    {
        var report = await ImportAsync(
            "ana@algebra.hr,Ana,Anić,0036512345,Student",
            "ana@algebra.hr,Ana,Anić,0036512346,Student");

        Assert.Equal(1, report.ImportedCount);
        Assert.Equal("Email se ponavlja – već je uvezen u retku 2.", Assert.Single(report.Rejected).Reason);
    }

    [Fact]
    public async Task Username_comes_from_the_email_and_stays_unique()
    {
        await _context.SeedAsync(TestUsers.Student(email: "ana.anic@fer.hr", username: "ana.anic", jmbag: "0036599999"));

        var report = await ImportAsync(
            "ana.anic@algebra.hr,Ana,Anić,0036512345,Student",
            "ana.anic@ffzg.hr,Ana,Anić,0036512346,Student");

        Assert.Equal(["ana.anic2", "ana.anic3"], report.Imported.Select(u => u.Username));
    }

    [Fact]
    public async Task Audit_log_gets_one_entry_per_imported_user()
    {
        var report = await ImportAsync(
            "ana@algebra.hr,Ana,Anić,0036512345,Student",
            "ne-email,Ivo,Ivić,0036512346,Student");

        var entry = Assert.Single(_context.Audit.Entries);
        Assert.Equal(AuditAction.UserImported, entry.Action);
        Assert.Equal("Ana Anić", entry.TargetName);
        Assert.DoesNotContain(Assert.Single(report.Imported).TemporaryPassword, entry.Description);
    }

    [Fact]
    public async Task Missing_columns_stop_the_whole_import()
    {
        var adminId = await SeedAdminAsync();

        var result = await Handler(adminId).Handle(
            new ImportUsersCommand("email,ime\nana@algebra.hr,Ana"), CancellationToken.None);

        Assert.Equal("UserImport.MissingColumns", result.Error.Code);
        Assert.Equal(1, _context.Db.Users.Count());
    }

    [Fact]
    public async Task File_without_users_is_an_error()
    {
        var adminId = await SeedAdminAsync();

        var result = await Handler(adminId).Handle(new ImportUsersCommand(Header), CancellationToken.None);

        Assert.Equal(UserImportErrors.NoRows, result.Error);
    }

    [Fact]
    public async Task Not_authenticated_returns_error()
    {
        var result = await Handler(null).Handle(
            new ImportUsersCommand($"{Header}\nana@algebra.hr,Ana,Anić,0036512345,Student"), CancellationToken.None);

        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
    }

    public void Dispose() => _context.Dispose();
}
