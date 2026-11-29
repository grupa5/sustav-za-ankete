namespace StudentSurveys.Infrastructure.Persistence.Seeding;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public SeedUserOptions Admin { get; init; } = new();

    public SeedUserOptions Student { get; init; } = new();

    public SeedUserOptions StudentAssociationMember { get; init; } = new();
}

public sealed class SeedUserOptions
{
    public string Email { get; init; } = string.Empty;

    public string Username { get; init; } = string.Empty;

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public string? Jmbag { get; init; }

    public string Password { get; init; } = string.Empty;
}
