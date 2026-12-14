using StudentSurveys.Core.Common;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Enums;
using StudentSurveys.Core.Exceptions;

namespace StudentSurveys.Core.Entities;

public class Survey : BaseEntity
{
    private readonly List<Question> _questions = [];

    private Survey()
    {
    }

    public Guid OrganizerId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public SurveyStatus Status { get; private set; }

    public IReadOnlyCollection<Question> Questions => _questions.AsReadOnly();

    public bool IsEditable => Status is SurveyStatus.Draft or SurveyStatus.Template;

    public static Survey Create(
        Guid organizerId,
        string title,
        string? description,
        SurveyStatus status,
        IReadOnlyList<Question> questions)
    {
        EnsureValidQuestions(status, questions);

        var survey = new Survey
        {
            OrganizerId = Guard.NotEmpty(organizerId, nameof(OrganizerId)),
            Title = Guard.MaxLength(title, SurveyRules.TitleMaxLength, nameof(Title)),
            Description = NormalizeDescription(description),
            Status = Guard.Defined(status, nameof(Status)),
        };

        survey._questions.AddRange(questions);

        return survey;
    }

    public void Update(string title, string? description, SurveyStatus status, IReadOnlyList<Question> questions)
    {
        if (!IsEditable)
        {
            throw new DomainException("Only a draft or a template can be edited.");
        }

        EnsureValidQuestions(status, questions);

        Title = Guard.MaxLength(title, SurveyRules.TitleMaxLength, nameof(Title));
        Description = NormalizeDescription(description);
        Status = Guard.Defined(status, nameof(Status));

        _questions.Clear();
        _questions.AddRange(questions);
    }

    private static void EnsureValidQuestions(SurveyStatus status, IReadOnlyList<Question> questions)
    {
        if (questions.Count > SurveyRules.MaxQuestions)
        {
            throw new DomainException($"A survey can have at most {SurveyRules.MaxQuestions} questions.");
        }

        if (status == SurveyStatus.Active && questions.Count == 0)
        {
            throw new DomainException("An active survey must contain at least one question.");
        }
    }

    private static string? NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var trimmed = description.Trim();

        if (trimmed.Length > SurveyRules.DescriptionMaxLength)
        {
            throw new DomainException(
                $"{nameof(Description)} must be at most {SurveyRules.DescriptionMaxLength} characters long.");
        }

        return trimmed;
    }
}
