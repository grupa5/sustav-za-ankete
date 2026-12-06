using StudentSurveys.Core.Common;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Exceptions;

namespace StudentSurveys.Core.Entities;

public class QuestionOption : BaseEntity
{
    private QuestionOption()
    {
    }

    public Guid QuestionId { get; private set; }

    public int Order { get; private set; }

    public string Text { get; private set; } = string.Empty;

    internal static QuestionOption Create(int order, string text)
    {
        if (order < 1)
        {
            throw new DomainException("Option order must start at 1.");
        }

        return new QuestionOption
        {
            Order = order,
            Text = Guard.MaxLength(text, SurveyRules.OptionTextMaxLength, nameof(Text)),
        };
    }
}
