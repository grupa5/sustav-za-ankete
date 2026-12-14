using Mediator;
using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Surveys.Common;

namespace StudentSuerverys.Application.Surveys.Queries.GetSurvey;

public sealed class GetSurveyQueryHandler(IDbContext dbContext, ICurrentUser currentUser)
    : IQueryHandler<GetSurveyQuery, Result<SurveyResponse>>
{
    public async ValueTask<Result<SurveyResponse>> Handle(GetSurveyQuery query, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Result<SurveyResponse>.Failure(AuthErrors.NotAuthenticated);

        var survey = await dbContext.Surveys
            .AsNoTracking()
            .Include(s => s.Questions).ThenInclude(q => q.Options)
            .SingleOrDefaultAsync(s => s.Id == query.SurveyId, cancellationToken);

        if (survey is null)
            return Result<SurveyResponse>.Failure(SurveyErrors.NotFound);

        if (survey.OrganizerId != userId)
            return Result<SurveyResponse>.Failure(SurveyErrors.NotOwner);

        return Result<SurveyResponse>.Success(SurveyResponse.FromEntity(survey));
    }
}
