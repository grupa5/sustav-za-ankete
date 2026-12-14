using Mediator;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Surveys.Common;
using StudentSuerverys.Application.Surveys.QuestionTypes;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.Commands.CreateSurvey;

public sealed record CreateSurveyCommand(
    string Title,
    string? Description,
    SurveyStatus Status,
    IReadOnlyList<QuestionInput> Questions) : ICommand<Result<CreateSurveyResponse>>, ISurveyContent;
