using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.Commands.CreateSurvey;

public sealed record CreateSurveyResponse(
    Guid Id,
    string Title,
    string? Description,
    SurveyStatus Status,
    Guid OrganizerId,
    DateTime CreatedAt,
    IReadOnlyList<CreateSurveyQuestionResponse> Questions)
{
    public static CreateSurveyResponse FromEntity(Survey survey) => new(
        survey.Id,
        survey.Title,
        survey.Description,
        survey.Status,
        survey.OrganizerId,
        survey.CreatedAt,
        survey.Questions
            .OrderBy(q => q.Order)
            .Select(CreateSurveyQuestionResponse.FromEntity)
            .ToList());
}

public sealed record CreateSurveyQuestionResponse(
    Guid Id,
    int Order,
    string Text,
    QuestionType Type,
    bool IsRequired,
    int? ScaleMax,
    IReadOnlyList<string> Options)
{
    public static CreateSurveyQuestionResponse FromEntity(Question question) => new(
        question.Id,
        question.Order,
        question.Text,
        question.Type,
        question.IsRequired,
        question.ScaleMax,
        question.Options
            .OrderBy(o => o.Order)
            .Select(o => o.Text)
            .ToList());
}
