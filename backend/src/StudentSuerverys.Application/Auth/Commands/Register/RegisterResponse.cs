using StudentSurveys.Core.Entities;

namespace StudentSuerverys.Application.Auth.Commands.Register;

public sealed record RegisterResponse(
    Guid Id,
    string Email,
    string Username,
    string FirstName,
    string LastName,
    string? Jmbag,
    string Role,
    DateTime CreatedAt)
{
    public static RegisterResponse From(User user) => new(
        user.Id,
        user.Email,
        user.Username,
        user.FirstName,
        user.LastName,
        user.Jmbag,
        user.Role.ToString(),
        user.CreatedAt);
}
