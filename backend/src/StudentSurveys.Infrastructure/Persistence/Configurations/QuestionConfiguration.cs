using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Entities;

namespace StudentSurveys.Infrastructure.Persistence.Configurations;

public class QuestionConfiguration : BaseEntityConfiguration<Question>
{
    public override void Configure(EntityTypeBuilder<Question> builder)
    {
        base.Configure(builder);

        builder.ToTable("questions");

        builder.Property(q => q.Text)
            .HasMaxLength(SurveyRules.QuestionTextMaxLength)
            .IsRequired();

        builder.Property(q => q.Type)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(q => q.Order).IsRequired();
        builder.Property(q => q.IsRequired).IsRequired();
        builder.Property(q => q.ScaleMax);

        builder.HasIndex(q => new { q.SurveyId, q.Order }).IsUnique();

        builder.HasMany(q => q.Options)
            .WithOne()
            .HasForeignKey(o => o.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(q => q.Options)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
