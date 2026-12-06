using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Entities;

namespace StudentSurveys.Infrastructure.Persistence.Configurations;

public class QuestionOptionConfiguration : BaseEntityConfiguration<QuestionOption>
{
    public override void Configure(EntityTypeBuilder<QuestionOption> builder)
    {
        base.Configure(builder);

        builder.ToTable("question_options");

        builder.Property(o => o.Text)
            .HasMaxLength(SurveyRules.OptionTextMaxLength)
            .IsRequired();

        builder.Property(o => o.Order).IsRequired();

        builder.HasIndex(o => new { o.QuestionId, o.Order }).IsUnique();
    }
}
