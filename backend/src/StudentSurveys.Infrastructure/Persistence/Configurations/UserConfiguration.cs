using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Entities;

namespace StudentSurveys.Infrastructure.Persistence.Configurations;

public class UserConfiguration : BaseEntityConfiguration<User>
{
    public override void Configure(EntityTypeBuilder<User> builder)
    {
        base.Configure(builder);

        builder.ToTable("users");

        builder.Property(u => u.Email)
            .HasColumnType("citext")
            .HasMaxLength(UserRules.EmailMaxLength)
            .IsRequired();
        builder.HasIndex(u => u.Email).IsUnique();

        builder.Property(u => u.Username)
            .HasColumnType("citext")
            .HasMaxLength(UserRules.UsernameMaxLength)
            .IsRequired();
        builder.HasIndex(u => u.Username).IsUnique();

        builder.Property(u => u.FirstName)
            .HasMaxLength(UserRules.NameMaxLength)
            .IsRequired();

        builder.Property(u => u.LastName)
            .HasMaxLength(UserRules.NameMaxLength)
            .IsRequired();

        builder.Property(u => u.Jmbag)
            .HasMaxLength(UserRules.JmbagLength)
            .IsFixedLength();
        builder.HasIndex(u => u.Jmbag).IsUnique();

        builder.Property(u => u.PasswordHash)
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(u => u.Role)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(u => u.IsActive)
            .IsRequired();

        builder.Property(u => u.FailedLoginAttempts)
            .IsRequired();

        builder.HasMany(u => u.RefreshTokens)
            .WithOne(t => t.User)
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
