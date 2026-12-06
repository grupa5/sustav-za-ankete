using Mediator;
using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Password.Rules;
using StudentSuerverys.Application.Users;

namespace StudentSuerverys.Application.Password.Commands.ChangePassword;

// SOLID – S (Single Responsibility): handler samo orkestrira promjenu lozinke (učitaj korisnika → provjeri trenutnu lozinku → primijeni pravila → hashiraj → spremi); format je u validatoru, pravila u IPasswordRule klasama, hashiranje u IPasswordService.
// SOLID – O (Open/Closed): pravila prolazi kao listu, pa se novo pravilo dodaje bez izmjene ovog handlera.
// SOLID – D (Dependency Inversion): ovisi samo o apstrakcijama (IDbContext, ICurrentUser, IPasswordService, IEnumerable<IPasswordRule>); konkretne klase spaja DI, a u testovima se zamjenjuju lažnima.
public sealed class ChangePasswordCommandHandler(
    IDbContext dbContext,
    ICurrentUser currentUser,
    IPasswordService passwordService,
    IEnumerable<IPasswordRule> passwordRules)
    : ICommandHandler<ChangePasswordCommand, Result<ChangePasswordResponse>>
{
    public async ValueTask<Result<ChangePasswordResponse>> Handle(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Result<ChangePasswordResponse>.Failure(AuthErrors.NotAuthenticated);

        var user = await dbContext.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
            return Result<ChangePasswordResponse>.Failure(UserErrors.NotFound);

        // SuccessRehashNeeded counts as success: a fresh hash is stored below anyway.
        // A wrong current password must not touch FailedLoginAttempts – that counter belongs to login.
        if (passwordService.VerifyPassword(user.PasswordHash, command.CurrentPassword) == PasswordCheckResult.Failed)
            return Result<ChangePasswordResponse>.Failure(PasswordErrors.InvalidCurrentPassword);

        var context = new PasswordChangeContext(command.CurrentPassword, command.NewPassword, user.Username);

        foreach (var rule in passwordRules)
        {
            if (rule.Check(context) is { } error)
                return Result<ChangePasswordResponse>.Failure(error);
        }

        user.ChangePasswordHash(passwordService.HashPassword(command.NewPassword));

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result<ChangePasswordResponse>.Success(new ChangePasswordResponse());
    }
}
