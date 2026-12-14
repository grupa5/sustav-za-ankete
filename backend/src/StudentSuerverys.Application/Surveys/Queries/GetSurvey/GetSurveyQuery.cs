using Mediator;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Surveys.Common;

namespace StudentSuerverys.Application.Surveys.Queries.GetSurvey;

public sealed record GetSurveyQuery(Guid SurveyId) : IQuery<Result<SurveyResponse>>;
