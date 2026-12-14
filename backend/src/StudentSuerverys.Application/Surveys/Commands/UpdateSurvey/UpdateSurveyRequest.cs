using StudentSuerverys.Application.Surveys.QuestionTypes;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.Commands.UpdateSurvey;

public sealed record UpdateSurveyRequest(
    string Title,
    string? Description,
    SurveyStatus Status,
    IReadOnlyList<QuestionInput> Questions)
{
    public UpdateSurveyCommand ToCommand(Guid surveyId) => new(surveyId, Title, Description, Status, Questions);
}
