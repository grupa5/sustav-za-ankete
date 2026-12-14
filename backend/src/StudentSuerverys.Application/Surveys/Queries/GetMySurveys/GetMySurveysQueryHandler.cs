using Mediator;
using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Surveys.Queries.GetMySurveys;

public sealed class GetMySurveysQueryHandler(IDbContext dbContext, ICurrentUser currentUser)
    : IQueryHandler<GetMySurveysQuery, Result<GetMySurveysResponse>>
{
    public async ValueTask<Result<GetMySurveysResponse>> Handle(GetMySurveysQuery query, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Result<GetMySurveysResponse>.Failure(AuthErrors.NotAuthenticated);

        var surveys = await dbContext.Surveys
            .AsNoTracking()
            .Where(s => s.OrganizerId == userId)
            .OrderByDescending(s => s.UpdatedAt ?? s.CreatedAt)
            .Select(s => new SurveySummaryResponse(
                s.Id,
                s.Title,
                s.Status,
                s.Questions.Count,
                s.CreatedAt,
                s.UpdatedAt))
            .ToListAsync(cancellationToken);

        return Result<GetMySurveysResponse>.Success(new GetMySurveysResponse(surveys));
    }
}
