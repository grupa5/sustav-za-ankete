using Mediator;
using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Auth.Commands.Login;

public sealed record LoginCommand(string Email, string Password) : ICommand<Result<LoginResponse>>;
