using StudentSurveys.Core.Entities;

namespace StudentSuerverys.Application.Users.Common;

public sealed record UserResponse(
    Guid Id,
    string Email,
    string Username,
    string FirstName,
    string LastName,
    string? Jmbag,
    string Role,
    bool IsActive,
    DateTime CreatedAt)
{
    public static UserResponse FromEntity(User user) => new(
        user.Id,
        user.Email,
        user.Username,
        user.FirstName,
        user.LastName,
        user.Jmbag,
        user.Role.ToString(),
        user.IsActive,
        user.CreatedAt);
}
