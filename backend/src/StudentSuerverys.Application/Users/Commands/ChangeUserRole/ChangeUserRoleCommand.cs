using Mediator;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Users.Common;

namespace StudentSuerverys.Application.Users.Commands.ChangeUserRole;

public sealed record ChangeUserRoleCommand(Guid UserId, string Role) : ICommand<Result<UserResponse>>;
