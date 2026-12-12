using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Entities;

namespace StudentSurveys.Infrastructure.Persistence.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable(AuditLogTable.Name);

        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedNever();

        builder.Property(l => l.OccurredAt).IsRequired();
        builder.HasIndex(l => l.OccurredAt).IsDescending();

        builder.Property(l => l.Action)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();
        builder.HasIndex(l => l.Action);

        builder.HasIndex(l => l.ActorId);
        builder.Property(l => l.ActorName)
            .HasMaxLength(AuditLogRules.NameMaxLength)
            .IsRequired();
        builder.Property(l => l.ActorEmail)
            .HasMaxLength(AuditLogRules.NameMaxLength);

        builder.HasIndex(l => l.TargetId);
        builder.Property(l => l.TargetName)
            .HasMaxLength(AuditLogRules.NameMaxLength);

        builder.Property(l => l.Description)
            .HasMaxLength(AuditLogRules.DescriptionMaxLength)
            .IsRequired();

        // No foreign keys to users/surveys on purpose: an audit entry must outlive whatever it describes.
    }
}

public static class AuditLogTable
{
    public const string Name = "audit_logs";
}
