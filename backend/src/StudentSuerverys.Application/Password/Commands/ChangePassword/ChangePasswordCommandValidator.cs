using FluentValidation;
using StudentSurveys.Core.Constants;

namespace StudentSuerverys.Application.Password.Commands.ChangePassword;

// SOLID – S (Single Responsibility): validator provjerava samo format zahtjeva (polja su popunjena i nisu predugačka); poslovna pravila nove lozinke su u IPasswordRule klasama.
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
