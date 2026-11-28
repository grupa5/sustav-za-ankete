using Mediator;
using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Auth.Commands.Logout;

public sealed record LogoutCommand(string RefreshToken) : ICommand<Result<LogoutResponse>>;
