using Mediator;
using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.AuditLogs;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;
using StudentSurveys.Core.Entities;

namespace StudentSuerverys.Application.Auth.Commands.Register;

public sealed class RegisterCommandHandler(IDbContext dbContext, IPasswordService passwordService, IAuditLogger auditLogger)
    : ICommandHandler<RegisterCommand, Result<RegisterResponse>>
{
    public async ValueTask<Result<RegisterResponse>> Handle(RegisterCommand command, CancellationToken cancellationToken)
    {
        var user = User.CreateStudent(
            command.Email,
            command.Username,
            command.FirstName,
            command.LastName,
            command.Jmbag,
            passwordService.HashPassword(command.Password));

        if (await dbContext.Users.AnyAsync(u => u.Email == user.Email, cancellationToken))
            return Result<RegisterResponse>.Failure(AuthErrors.EmailTaken);

        if (await dbContext.Users.AnyAsync(u => u.Username == user.Username, cancellationToken))
            return Result<RegisterResponse>.Failure(AuthErrors.UsernameTaken);

        if (await dbContext.Users.AnyAsync(u => u.Jmbag == user.Jmbag, cancellationToken))
            return Result<RegisterResponse>.Failure(AuthErrors.JmbagTaken);

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(AuditEntries.UserRegistered(user));

        return Result<RegisterResponse>.Success(RegisterResponse.From(user));
    }
}
