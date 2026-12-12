using Mediator;
using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.AuditLogs;
using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Users.Common;

namespace StudentSuerverys.Application.Users.Commands.UpdateCurrentUser;


public sealed class UpdateCurrentUserCommandHandler(IDbContext dbContext, ICurrentUser currentUser, IAuditLogger auditLogger) : ICommandHandler<UpdateCurrentUserCommand, Result<UserResponse>>
{
    public async ValueTask<Result<UserResponse>> Handle(UpdateCurrentUserCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId) return Result<UserResponse>.Failure(AuthErrors.NotAuthenticated);

        var user = await dbContext.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null) return Result<UserResponse>.Failure(UserErrors.NotFound);

        var username = command.Username.Trim();

        if (await dbContext.Users.AnyAsync(u => u.Username == username && u.Id != userId, cancellationToken))
            return Result<UserResponse>.Failure(AuthErrors.UsernameTaken);

        var oldUsername = user.Username;
        var oldName = AuditEntries.FullName(user);

        user.ChangeUsername(username);
        user.ChangeName(command.FirstName, command.LastName);

        await dbContext.SaveChangesAsync(cancellationToken);

        var changes = new List<string>();
        if (user.Username != oldUsername) changes.Add($"korisničko ime ({oldUsername} → {user.Username})");
        if (AuditEntries.FullName(user) != oldName) changes.Add($"ime i prezime ({oldName} → {AuditEntries.FullName(user)})");

        if (changes.Count > 0) await auditLogger.LogAsync(AuditEntries.ProfileUpdated(user, changes));

        return Result<UserResponse>.Success(UserResponse.FromEntity(user));
    }
}
