using StudentSurveys.Core.Common;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Enums;
using StudentSurveys.Core.Exceptions;

namespace StudentSurveys.Core.Entities;

// SOLID – S (Single Responsibility): entitet čuva samo pravila koja vrijede za SVAKO pitanje
// (redni broj, duljina teksta, broj i duljina opcija). Pravila koja ovise o tipu pitanja
// (npr. "ocjena mora imati skalu") nisu ovdje nego u zasebnim klasama IQuestionTypeRules
// u Application sloju – zato se ova klasa ne mijenja kad se doda novi tip pitanja.
public class Question : BaseEntity
{
    private readonly List<QuestionOption> _options = [];

    private Question()
    {
    }

    public Guid SurveyId { get; private set; }

    public int Order { get; private set; }

    public string Text { get; private set; } = string.Empty;

    public QuestionType Type { get; private set; }

    public bool IsRequired { get; private set; }

    public int? ScaleMax { get; private set; }

    public IReadOnlyCollection<QuestionOption> Options => _options.AsReadOnly();

    public static Question Create(
        int order,
        string text,
        QuestionType type,
        bool isRequired,
        IReadOnlyList<string> options,
        int? scaleMax)
    {
        if (order < 1)
        {
            throw new DomainException("Question order must start at 1.");
        }

        if (options.Count > SurveyRules.MaxChoiceOptions)
        {
            throw new DomainException($"A question can have at most {SurveyRules.MaxChoiceOptions} options.");
        }

        var question = new Question
        {
            Order = order,
            Text = Guard.MaxLength(text, SurveyRules.QuestionTextMaxLength, nameof(Text)),
            Type = Guard.Defined(type, nameof(Type)),
            IsRequired = isRequired,
            ScaleMax = scaleMax,
        };

        question._options.AddRange(options.Select((option, index) => QuestionOption.Create(index + 1, option)));

        return question;
    }
}
