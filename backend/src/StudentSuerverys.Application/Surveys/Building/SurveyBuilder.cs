using StudentSuerverys.Application.Surveys.QuestionTypes;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.Building;

public sealed class SurveyBuilder
{
    public const string CopySuffix = " (kopija)";

    private readonly List<QuestionInput> _questions = [];
    private Guid _organizerId;
    private string _title = string.Empty;
    private string? _description;
    private SurveyStatus _status = SurveyStatus.Draft;

    private SurveyBuilder()
    {
    }

    public static SurveyBuilder For(Guid organizerId) => new() { _organizerId = organizerId };

    public static SurveyBuilder CopyOf(Survey source) =>
        For(source.OrganizerId)
            .WithTitle(CopyTitle(source.Title))
            .WithDescription(source.Description)
            .WithStatus(SurveyStatus.Draft)
            .WithQuestions(source.Questions.OrderBy(q => q.Order).Select(ToInput));

    public SurveyBuilder WithTitle(string title)
    {
        _title = title.Trim();
        return this;
    }

    public SurveyBuilder WithDescription(string? description)
    {
        _description = description;
        return this;
    }

    public SurveyBuilder WithStatus(SurveyStatus status)
    {
        _status = status;
        return this;
    }

    public SurveyBuilder WithQuestions(IEnumerable<QuestionInput> questions)
    {
        _questions.Clear();
        _questions.AddRange(questions);
        return this;
    }

    public SurveyBuilder AddQuestion(QuestionInput question)
    {
        _questions.Add(question);
        return this;
    }

    public IReadOnlyList<Question> BuildQuestions() =>
        _questions
            .Select((q, index) => Question.Create(
                index + 1,
                q.Text.Trim(),
                q.Type,
                q.IsRequired,
                (q.Options ?? []).Select(o => o.Trim()).ToList(),
                q.ScaleMax))
            .ToList();

    public Survey Build() => Survey.Create(_organizerId, _title, _description, _status, BuildQuestions());

    public void ApplyTo(Survey survey) => survey.Update(_title, _description, _status, BuildQuestions());

    private static string CopyTitle(string title)
    {
        var maxBaseLength = SurveyRules.TitleMaxLength - CopySuffix.Length;
        var trimmed = title.Length > maxBaseLength ? title[..maxBaseLength].TrimEnd() : title;
        return trimmed + CopySuffix;
    }

    private static QuestionInput ToInput(Question question) => new(
        question.Text,
        question.Type,
        question.IsRequired,
        question.Options.OrderBy(o => o.Order).Select(o => o.Text).ToList(),
        question.ScaleMax);
}
