using Mediator;
using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.Auth.Common;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Auth.Commands.RefreshTokens;

public sealed class RefreshTokensCommandHandler(
    IDbContext dbContext,
    ITokenService tokenService,
    AuthTokenIssuer tokenIssuer,
    TimeProvider timeProvider)
    : ICommandHandler<RefreshTokensCommand, Result<RefreshTokensResponse>>
{
    public async ValueTask<Result<RefreshTokensResponse>> Handle(RefreshTokensCommand command, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var tokenHash = tokenService.HashRefreshToken(command.RefreshToken);

        var storedToken = await dbContext.RefreshTokens
            .Include(t => t.User)
            .SingleOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (storedToken is null)
            return Result<RefreshTokensResponse>.Failure(AuthErrors.InvalidRefreshToken);

        if (storedToken.IsRevoked)
        {
            await RevokeSessionAsync(storedToken.SessionId, now, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            return Result<RefreshTokensResponse>.Failure(AuthErrors.InvalidRefreshToken);
        }

        var user = storedToken.User;

        if (!storedToken.IsActive(now) || !user.IsActive || user.IsLockedOut(now)) return Result<RefreshTokensResponse>.Failure(AuthErrors.InvalidRefreshToken);

        storedToken.Revoke(now);

        var tokens = tokenIssuer.Issue(user, storedToken.SessionId, now);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result<RefreshTokensResponse>.Success(RefreshTokensResponse.From(tokens));
    }

    private async Task RevokeSessionAsync(Guid sessionId, DateTime now, CancellationToken cancellationToken)
    {
        var activeTokens = await dbContext.RefreshTokens
            .Where(t => t.SessionId == sessionId && t.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.Revoke(now);
        }
    }
}
