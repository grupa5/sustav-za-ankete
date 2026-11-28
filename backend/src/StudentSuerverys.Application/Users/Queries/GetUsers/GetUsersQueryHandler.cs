using Mediator;
using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Users.Common;

namespace StudentSuerverys.Application.Users.Queries.GetUsers;

public sealed class GetUsersQueryHandler(IDbContext dbContext)
    : IQueryHandler<GetUsersQuery, Result<GetUsersResponse>>
{
    public async ValueTask<Result<GetUsersResponse>> Handle(GetUsersQuery query, CancellationToken cancellationToken)
    {
        var users = await dbContext.Users
            .AsNoTracking()
            .OrderBy(u => u.LastName)
            .ThenBy(u => u.FirstName)
            .ToListAsync(cancellationToken);

        return Result<GetUsersResponse>.Success(
            new GetUsersResponse(users.Select(UserResponse.FromEntity).ToList()));
    }
}
