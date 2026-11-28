using FluentValidation;
using StudentSurveys.Core.Constants;

namespace StudentSuerverys.Application.Auth.Commands.Login;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .MaximumLength(UserRules.EmailMaxLength);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MaximumLength(UserRules.PasswordMaxLength);
    }
}
