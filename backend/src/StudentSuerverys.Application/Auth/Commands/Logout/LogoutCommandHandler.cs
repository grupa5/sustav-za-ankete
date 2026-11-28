using Mediator;
using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Auth.Commands.Logout;

public sealed class LogoutCommandHandler(
    IDbContext dbContext,
    ITokenService tokenService,
    TimeProvider timeProvider)
    : ICommandHandler<LogoutCommand, Result<LogoutResponse>>
{
    public async ValueTask<Result<LogoutResponse>> Handle(LogoutCommand command, CancellationToken cancellationToken)
    {
        var tokenHash = tokenService.HashRefreshToken(command.RefreshToken);

        var sessionId = await dbContext.RefreshTokens
            .Where(t => t.TokenHash == tokenHash)
            .Select(t => (Guid?)t.SessionId)
            .SingleOrDefaultAsync(cancellationToken);

        if (sessionId is null) return Result<LogoutResponse>.Success(new LogoutResponse());

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var activeTokens = await dbContext.RefreshTokens
            .Where(t => t.SessionId == sessionId && t.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.Revoke(now);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result<LogoutResponse>.Success(new LogoutResponse());
    }
}
