using Mediator;
using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Users.Queries.GetCurrentUser;

public sealed record GetCurrentUserQuery : IQuery<Result<GetCurrentUserResponse>>;
