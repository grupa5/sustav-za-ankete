using StudentSuerverys.Application.Surveys.Common;

namespace StudentSuerverys.Application.Surveys.Commands.DuplicateSurvey;

public sealed record DuplicateSurveyCommand(Guid SurveyId) : ISurveyCommand;
