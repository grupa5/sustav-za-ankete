using StudentSuerverys.Application.Users.Common;

namespace StudentSuerverys.Application.Users.Queries.GetUsers;

public sealed record GetUsersResponse(IReadOnlyList<UserResponse> Users);
