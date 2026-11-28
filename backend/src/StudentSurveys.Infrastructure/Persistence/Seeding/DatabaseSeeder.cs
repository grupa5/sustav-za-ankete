using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;

namespace StudentSurveys.Infrastructure.Persistence.Seeding;

public sealed class DatabaseSeeder(
    ApplicationDbContext dbContext,
    IPasswordService passwordService,
    IOptions<SeedOptions> options,
    ILogger<DatabaseSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var seed = options.Value;

        await SeedUserAsync(seed.Admin, UserRole.Admin, cancellationToken);
        await SeedUserAsync(seed.StudentAssociationMember, UserRole.StudentAssociationMember, cancellationToken);
        await SeedUserAsync(seed.Student, UserRole.Student, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedUserAsync(SeedUserOptions seedUser, UserRole role, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(seedUser.Password))
        {
            logger.LogInformation("Seed user for role {Role} skipped: no password configured.", role);
            return;
        }

        var email = User.NormalizeEmail(seedUser.Email);
        var username = seedUser.Username.Trim();

        var exists = await dbContext.Users.AnyAsync(
            u => u.Email == email || u.Username == username,
            cancellationToken);

        if (exists)
        {
            return;
        }

        var user = User.Create(
            email,
            username,
            seedUser.FirstName,
            seedUser.LastName,
            seedUser.Jmbag,
            passwordService.HashPassword(seedUser.Password),
            role);

        dbContext.Users.Add(user);

        logger.LogInformation("Seed user {Email} with role {Role} created.", email, role);
    }
}
