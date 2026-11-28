using Mediator;
using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Users.Common;

namespace StudentSuerverys.Application.Users.Queries.GetCurrentUser;

public sealed class GetCurrentUserQueryHandler(
    IDbContext dbContext,
    ICurrentUser currentUser,
    IPermissionService permissionService)
    : IQueryHandler<GetCurrentUserQuery, Result<GetCurrentUserResponse>>
{
    public async ValueTask<Result<GetCurrentUserResponse>> Handle(GetCurrentUserQuery query, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Result<GetCurrentUserResponse>.Failure(AuthErrors.NotAuthenticated);

        var user = await dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
            return Result<GetCurrentUserResponse>.Failure(UserErrors.NotFound);

        return Result<GetCurrentUserResponse>.Success(new GetCurrentUserResponse(
            UserResponse.FromEntity(user),
            permissionService.GetPermissions(user.Role)));
    }
}
