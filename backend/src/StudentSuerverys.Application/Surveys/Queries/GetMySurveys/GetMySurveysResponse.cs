using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.Queries.GetMySurveys;

public sealed record GetMySurveysResponse(IReadOnlyList<SurveySummaryResponse> Surveys);

public sealed record SurveySummaryResponse(
    Guid Id,
    string Title,
    SurveyStatus Status,
    int QuestionCount,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
