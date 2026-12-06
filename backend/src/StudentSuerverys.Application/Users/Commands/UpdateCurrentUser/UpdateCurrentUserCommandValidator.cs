using FluentValidation;
using StudentSurveys.Core.Constants;

namespace StudentSuerverys.Application.Users.Commands.UpdateCurrentUser;

public sealed class UpdateCurrentUserCommandValidator : AbstractValidator<UpdateCurrentUserCommand>
{
    public UpdateCurrentUserCommandValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty()
            .MaximumLength(UserRules.NameMaxLength);

        RuleFor(x => x.LastName)
            .NotEmpty()
            .MaximumLength(UserRules.NameMaxLength);

        RuleFor(x => x.Username)
            .NotEmpty()
            .Length(UserRules.UsernameMinLength, UserRules.UsernameMaxLength)
            .Matches(UserRules.UsernamePattern)
            .WithMessage("'Username' may contain only letters, digits, '.', '_' and '-'.");
    }
}
