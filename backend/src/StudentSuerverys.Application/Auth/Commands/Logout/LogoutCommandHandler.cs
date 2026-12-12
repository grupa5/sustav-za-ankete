using Mediator;
using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.AuditLogs;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Auth.Commands.Logout;

public sealed class LogoutCommandHandler(
    IDbContext dbContext,
    ITokenService tokenService,
    TimeProvider timeProvider,
    IAuditLogger auditLogger)
    : ICommandHandler<LogoutCommand, Result<LogoutResponse>>
{
    public async ValueTask<Result<LogoutResponse>> Handle(LogoutCommand command, CancellationToken cancellationToken)
    {
        var tokenHash = tokenService.HashRefreshToken(command.RefreshToken);

        var session = await dbContext.RefreshTokens
            .Where(t => t.TokenHash == tokenHash)
            .Select(t => new { t.SessionId, t.UserId, t.User.FirstName, t.User.LastName, t.User.Email })
            .SingleOrDefaultAsync(cancellationToken);

        if (session is null) return Result<LogoutResponse>.Success(new LogoutResponse());

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var activeTokens = await dbContext.RefreshTokens
            .Where(t => t.SessionId == session.SessionId && t.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.Revoke(now);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        // Logging out of a session that has already ended changes nothing, so it is not recorded again.
        if (activeTokens.Count > 0)
        {
            await auditLogger.LogAsync(AuditEntries.LoggedOut(
                session.UserId,
                AuditEntries.FullName(session.FirstName, session.LastName, session.Email),
                session.Email));
        }

        return Result<LogoutResponse>.Success(new LogoutResponse());
    }
}
