using FluentValidation;
using StudentSurveys.Core.Constants;

namespace StudentSuerverys.Application.Password.Commands.ChangePassword;

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty()
            .MaximumLength(UserRules.PasswordMaxLength);

        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MaximumLength(UserRules.PasswordMaxLength);
    }
}
