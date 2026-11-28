using Mediator;
using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Users.Queries.GetUsers;

public sealed record GetUsersQuery : IQuery<Result<GetUsersResponse>>;
