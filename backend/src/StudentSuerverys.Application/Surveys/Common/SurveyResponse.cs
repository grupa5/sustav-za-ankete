using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.Common;

public sealed record SurveyResponse(
    Guid Id,
    string Title,
    string? Description,
    SurveyStatus Status,
    Guid OrganizerId,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    IReadOnlyList<SurveyQuestionResponse> Questions)
{
    public static SurveyResponse FromEntity(Survey survey) => new(
        survey.Id,
        survey.Title,
        survey.Description,
        survey.Status,
        survey.OrganizerId,
        survey.CreatedAt,
        survey.UpdatedAt,
        survey.Questions
            .OrderBy(q => q.Order)
            .Select(SurveyQuestionResponse.FromEntity)
            .ToList());
}

public sealed record SurveyQuestionResponse(
    Guid Id,
    int Order,
    string Text,
    QuestionType Type,
    bool IsRequired,
    int? ScaleMax,
    IReadOnlyList<string> Options)
{
    public static SurveyQuestionResponse FromEntity(Question question) => new(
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
