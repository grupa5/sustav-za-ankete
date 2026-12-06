using StudentSurveys.Core.Common;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Enums;
using StudentSurveys.Core.Exceptions;

namespace StudentSurveys.Core.Entities;

// SOLID – S (Single Responsibility): Survey zna samo pravila same ankete (naslov, opis,
// najviše 20 pitanja, aktivna anketa mora imati pitanje). Ne zna ništa o HTTP-u, bazi ni
// validaciji pojedinih tipova pitanja – jedini razlog za promjenu su pravila ankete.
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

    public static Survey Create(
        Guid organizerId,
        string title,
        string? description,
        SurveyStatus status,
        IReadOnlyList<Question> questions)
    {
        if (questions.Count > SurveyRules.MaxQuestions)
        {
            throw new DomainException($"A survey can have at most {SurveyRules.MaxQuestions} questions.");
        }

        if (status == SurveyStatus.Active && questions.Count == 0)
        {
            throw new DomainException("An active survey must contain at least one question.");
        }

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
