using System.Net.Mail;
using FluentValidation;
using StudentSurveys.Core.Constants;

namespace StudentSuerverys.Application.Auth.Commands.Register;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .MaximumLength(UserRules.EmailMaxLength)
            .Must(BeValidEmail).WithMessage("'Email' is not a valid email address.");

        RuleFor(x => x.Username)
            .NotEmpty()
            .Length(UserRules.UsernameMinLength, UserRules.UsernameMaxLength)
            .Matches(UserRules.UsernamePattern)
            .WithMessage("'Username' may contain only letters, digits, '.', '_' and '-'.");

        RuleFor(x => x.Password)
            .NotEmpty()
            .Length(UserRules.PasswordMinLength, UserRules.PasswordMaxLength);

        RuleFor(x => x.FirstName)
            .NotEmpty()
            .MaximumLength(UserRules.NameMaxLength);

        RuleFor(x => x.LastName)
            .NotEmpty()
            .MaximumLength(UserRules.NameMaxLength);

        RuleFor(x => x.Jmbag)
            .NotEmpty()
            .Matches(UserRules.JmbagPattern)
            .WithMessage($"'Jmbag' must have exactly {UserRules.JmbagLength} digits.");
    }

    private static bool BeValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        var trimmed = email.Trim();

        return MailAddress.TryCreate(trimmed, out var address)
               && address.Address == trimmed
               && address.Host.Contains('.');
    }
}
