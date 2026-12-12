using Mediator;
using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.AuditLogs;
using StudentSuerverys.Application.Auth.Common;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Auth.Commands.Login;

public sealed class LoginCommandHandler(
    IDbContext dbContext,
    IPasswordService passwordService,
    AuthTokenIssuer tokenIssuer,
    TimeProvider timeProvider,
    IAuditLogger auditLogger)
    : ICommandHandler<LoginCommand, Result<LoginResponse>>
{
    public async ValueTask<Result<LoginResponse>> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var email = command.Email.Trim().ToLowerInvariant();

        var user = await dbContext.Users.SingleOrDefaultAsync(u => u.Email == email, cancellationToken);

        if (user is null)
        {
            await auditLogger.LogAsync(AuditEntries.LoginFailedUnknownEmail(email));
            return Result<LoginResponse>.Failure(AuthErrors.InvalidCredentials);
        }

        if (user.IsLockedOut(now)) return Result<LoginResponse>.Failure(AuthErrors.AccountLocked(user.LockoutEndsAt!.Value));

        var passwordCheck = passwordService.VerifyPassword(user.PasswordHash, command.Password);

        if (passwordCheck == PasswordCheckResult.Failed)
        {
            user.RegisterFailedLogin(now);
            await dbContext.SaveChangesAsync(cancellationToken);

            await auditLogger.LogAsync(AuditEntries.LoginFailed(user));

            if (!user.IsLockedOut(now)) return Result<LoginResponse>.Failure(AuthErrors.InvalidCredentials);

            await auditLogger.LogAsync(AuditEntries.AccountLocked(user));
            return Result<LoginResponse>.Failure(AuthErrors.AccountLocked(user.LockoutEndsAt!.Value));
        }

        if (!user.IsActive)
        {
            await auditLogger.LogAsync(AuditEntries.LoginDeniedDeactivated(user));
            return Result<LoginResponse>.Failure(AuthErrors.AccountDeactivated);
        }

        if (passwordCheck == PasswordCheckResult.SuccessRehashNeeded) user.ChangePasswordHash(passwordService.HashPassword(command.Password));

        user.RegisterSuccessfulLogin(now);

        var tokens = tokenIssuer.Issue(user, sessionId: Guid.CreateVersion7(), now);

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(AuditEntries.LoginSucceeded(user));

        return Result<LoginResponse>.Success(LoginResponse.From(tokens));
    }
}
