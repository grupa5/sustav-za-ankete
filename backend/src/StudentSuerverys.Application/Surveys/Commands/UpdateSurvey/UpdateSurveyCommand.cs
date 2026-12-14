using StudentSuerverys.Application.Surveys.Common;
using StudentSuerverys.Application.Surveys.QuestionTypes;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.Commands.UpdateSurvey;

public sealed record UpdateSurveyCommand(
    Guid SurveyId,
    string Title,
    string? Description,
    SurveyStatus Status,
    IReadOnlyList<QuestionInput> Questions) : ISurveyCommand, ISurveyContent;
