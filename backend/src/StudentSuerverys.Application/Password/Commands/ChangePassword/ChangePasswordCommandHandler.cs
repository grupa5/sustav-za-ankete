using Mediator;
using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.AuditLogs;
using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Users;

namespace StudentSuerverys.Application.Password.Commands.ChangePassword;

public sealed class ChangePasswordCommandHandler(
    IDbContext dbContext,
    ICurrentUser currentUser,
    IPasswordService passwordService,
    TimeProvider timeProvider,
    IAuditLogger auditLogger)
    : ICommandHandler<ChangePasswordCommand, Result<ChangePasswordResponse>>
{
    public async ValueTask<Result<ChangePasswordResponse>> Handle(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Result<ChangePasswordResponse>.Failure(AuthErrors.NotAuthenticated);

        var user = await dbContext.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
            return Result<ChangePasswordResponse>.Failure(UserErrors.NotFound);

        if (passwordService.VerifyPassword(user.PasswordHash, command.CurrentPassword) == PasswordCheckResult.Failed)
            return Result<ChangePasswordResponse>.Failure(PasswordErrors.InvalidCurrentPassword);

        if (!PasswordPolicies.IsLongEnough(command.NewPassword))
            return Result<ChangePasswordResponse>.Failure(PasswordErrors.TooShort);

        if (!PasswordPolicies.IsDifferentFromCurrent(command.CurrentPassword, command.NewPassword))
            return Result<ChangePasswordResponse>.Failure(PasswordErrors.SameAsCurrent);

        var now = timeProvider.GetUtcNow().UtcDateTime;

        user.ChangePasswordHash(passwordService.HashPassword(command.NewPassword));

        var currentSessionId = currentUser.SessionId;

        var otherSessionTokens = await dbContext.RefreshTokens
            .Where(t => t.UserId == user.Id
                        && t.RevokedAt == null
                        && (currentSessionId == null || t.SessionId != currentSessionId))
            .ToListAsync(cancellationToken);

        foreach (var token in otherSessionTokens)
        {
            token.Revoke(now);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var revokedSessions = otherSessionTokens.Select(t => t.SessionId).Distinct().Count();

        await auditLogger.LogAsync(AuditEntries.PasswordChanged(user, revokedSessions));

        return Result<ChangePasswordResponse>.Success(new ChangePasswordResponse(now, revokedSessions));
    }
}
