using StudentSuerverys.Application.Users.Common;

namespace StudentSuerverys.Application.Users.Queries.GetCurrentUser;

public sealed record GetCurrentUserResponse(UserResponse User, IReadOnlyList<string> Permissions);
