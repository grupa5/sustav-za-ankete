using FluentValidation;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Users.Commands.ChangeUserRole;

public sealed class ChangeUserRoleCommandValidator : AbstractValidator<ChangeUserRoleCommand>
{
    public ChangeUserRoleCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty();

        RuleFor(x => x.Role)
            .NotEmpty()
            .Must(BeKnownRole)
            .WithMessage($"'Role' must be one of: {string.Join(", ", Enum.GetNames<UserRole>())}.");
    }

    private static bool BeKnownRole(string? role) => role is not null && Enum.GetNames<UserRole>().Contains(role, StringComparer.Ordinal);
}
