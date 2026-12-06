using Mediator;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Users.Common;

namespace StudentSuerverys.Application.Users.Commands.UpdateCurrentUser;

public sealed record UpdateCurrentUserCommand(
    string FirstName,
    string LastName,
    string Username) : ICommand<Result<UserResponse>>;
