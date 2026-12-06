using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Entities;

namespace StudentSurveys.Infrastructure.Persistence.Configurations;

public class SurveyConfiguration : BaseEntityConfiguration<Survey>
{
    public override void Configure(EntityTypeBuilder<Survey> builder)
    {
        base.Configure(builder);

        builder.ToTable("surveys");

        builder.Property(s => s.Title)
            .HasMaxLength(SurveyRules.TitleMaxLength)
            .IsRequired();

        builder.Property(s => s.Description)
            .HasMaxLength(SurveyRules.DescriptionMaxLength);

        builder.Property(s => s.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(s => s.OrganizerId).IsRequired();
        builder.HasIndex(s => s.OrganizerId);

        // A user who organised surveys cannot be deleted by accident.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(s => s.OrganizerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(s => s.Questions)
            .WithOne()
            .HasForeignKey(q => q.SurveyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(s => s.Questions)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
