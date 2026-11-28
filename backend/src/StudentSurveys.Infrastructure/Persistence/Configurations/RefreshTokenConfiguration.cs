using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentSurveys.Core.Entities;

namespace StudentSurveys.Infrastructure.Persistence.Configurations;

public class RefreshTokenConfiguration : BaseEntityConfiguration<RefreshToken>
{
    public override void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        base.Configure(builder);

        builder.ToTable("refresh_tokens");

        builder.Property(t => t.TokenHash)
            .HasMaxLength(64)
            .IsRequired();
        builder.HasIndex(t => t.TokenHash).IsUnique();

        builder.Property(t => t.SessionId).IsRequired();
        builder.HasIndex(t => t.SessionId);

        builder.Property(t => t.ExpiresAt).IsRequired();
    }
}
