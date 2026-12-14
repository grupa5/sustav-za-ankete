using Mediator;
using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Surveys.Common;

public interface ISurveyCommand : ICommand<Result<SurveyResponse>>
{
    Guid SurveyId { get; }
}
