using Mediator;
using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Password.Commands.ChangePassword;

public sealed record ChangePasswordCommand(string CurrentPassword, string NewPassword)
    : ICommand<Result<ChangePasswordResponse>>;
