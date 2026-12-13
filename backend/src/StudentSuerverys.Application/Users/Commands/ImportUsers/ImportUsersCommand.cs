using Mediator;
using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Users.Commands.ImportUsers;

public sealed record ImportUsersCommand(string Content) : ICommand<Result<ImportUsersResponse>>;
