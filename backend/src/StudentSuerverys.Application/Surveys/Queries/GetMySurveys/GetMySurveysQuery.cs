using Mediator;
using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Surveys.Queries.GetMySurveys;

public sealed record GetMySurveysQuery : IQuery<Result<GetMySurveysResponse>>;
