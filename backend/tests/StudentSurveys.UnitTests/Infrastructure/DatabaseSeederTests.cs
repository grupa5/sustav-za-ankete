using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StudentSurveys.Core.Enums;
using StudentSurveys.Infrastructure.Persistence.Seeding;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Infrastructure;

public class DatabaseSeederTests : IDisposable
{
    private readonly HandlerTestContext _context = new();

    private static SeedOptions Options(string adminPassword = "admin123", string memberPassword = "clan123", string studentPassword = "student123") => new()
    {
        Admin = new SeedUserOptions
        {
            Email = "Admin@Algebra.hr",
            Username = "admin",
            FirstName = "System",
            LastName = "Admin",
            Password = adminPassword,
        },
        StudentAssociationMember = new SeedUserOptions
        {
            Email = "clan.udruge@algebra.hr",
            Username = "clan.udruge",
            FirstName = "Clan",
            LastName = "Udruge",
            Jmbag = "0000000002",
            Password = memberPassword,
        },
        Student = new SeedUserOptions
        {
            Email = "student@algebra.hr",
            Username = "student",
            FirstName = "Test",
            LastName = "Student",
            Jmbag = "0000000001",
            Password = studentPassword,
        },
    };

    private DatabaseSeeder Seeder(SeedOptions options) =>
        new(_context.Db, _context.Passwords, Microsoft.Extensions.Options.Options.Create(options), NullLogger<DatabaseSeeder>.Instance);

    [Fact]
    public async Task Creates_one_user_per_role()
    {
        await Seeder(Options()).SeedAsync();

        var users = await _context.Db.Users.ToListAsync();
        Assert.Equal(3, users.Count);
        Assert.Contains(users, u => u.Role == UserRole.Admin && u.Email == "admin@algebra.hr" && u.Jmbag == null);
        Assert.Contains(users, u => u.Role == UserRole.StudentAssociationMember && u.Jmbag == "0000000002");
        Assert.Contains(users, u => u.Role == UserRole.Student && u.Jmbag == "0000000001");
        Assert.All(users, u => Assert.True(u.IsActive));
    }

    [Fact]
    public async Task Stores_hashed_password()
    {
        await Seeder(Options()).SeedAsync();

        var admin = await _context.Db.Users.SingleAsync(u => u.Role == UserRole.Admin);
        Assert.Equal(FakePasswordService.Prefix + "admin123", admin.PasswordHash);
    }

    [Fact]
    public async Task Running_twice_does_not_create_duplicates()
    {
        await Seeder(Options()).SeedAsync();
        _context.Db.ChangeTracker.Clear();

        await Seeder(Options()).SeedAsync();

        Assert.Equal(3, await _context.Db.Users.CountAsync());
    }

    [Fact]
    public async Task Existing_user_is_not_overwritten()
    {
        await Seeder(Options()).SeedAsync();
        _context.Db.ChangeTracker.Clear();

        await Seeder(Options(adminPassword: "new-password")).SeedAsync();

        var admin = await _context.Db.Users.SingleAsync(u => u.Role == UserRole.Admin);
        Assert.Equal(FakePasswordService.Prefix + "admin123", admin.PasswordHash);
    }

    [Fact]
    public async Task User_without_password_is_skipped()
    {
        await Seeder(Options(memberPassword: "", studentPassword: " ")).SeedAsync();

        var users = await _context.Db.Users.ToListAsync();
        Assert.Single(users);
        Assert.Equal(UserRole.Admin, users[0].Role);
    }

    public void Dispose() => _context.Dispose();
}
