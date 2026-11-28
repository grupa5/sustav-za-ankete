using Mediator;
using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Auth.Commands.RefreshTokens;

public sealed record RefreshTokensCommand(string RefreshToken) : ICommand<Result<RefreshTokensResponse>>;
