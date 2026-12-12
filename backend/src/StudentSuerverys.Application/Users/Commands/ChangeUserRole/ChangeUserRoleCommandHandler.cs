using Mediator;
using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.AuditLogs;
using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Users.Common;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Users.Commands.ChangeUserRole;

public sealed class ChangeUserRoleCommandHandler(IDbContext dbContext, ICurrentUser currentUser, IAuditLogger auditLogger) : ICommandHandler<ChangeUserRoleCommand, Result<UserResponse>>
{
    public async ValueTask<Result<UserResponse>> Handle(ChangeUserRoleCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } currentUserId) return Result<UserResponse>.Failure(AuthErrors.NotAuthenticated);

        if (command.UserId == currentUserId) return Result<UserResponse>.Failure(UserErrors.CannotChangeOwnRole);

        var user = await dbContext.Users.SingleOrDefaultAsync(u => u.Id == command.UserId, cancellationToken);

        if (user is null) return Result<UserResponse>.Failure(UserErrors.NotFound);

        var role = Enum.Parse<UserRole>(command.Role);

        if (role != UserRole.Admin && user.Jmbag is null) return Result<UserResponse>.Failure(UserErrors.JmbagRequiredForRole);

        if (user.Role != role)
        {
            var admin = await dbContext.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == currentUserId, cancellationToken);

            if (admin is null) return Result<UserResponse>.Failure(AuthErrors.NotAuthenticated);

            var previousRole = user.Role;
            user.ChangeRole(role);
            await dbContext.SaveChangesAsync(cancellationToken);

            await auditLogger.LogAsync(AuditEntries.UserRoleChanged(admin, user, previousRole, role));
        }

        return Result<UserResponse>.Success(UserResponse.FromEntity(user));
    }
}
