using FluentValidation;
using StudentSurveys.Core.Constants;

namespace StudentSuerverys.Application.Users.Commands.ImportUsers;

public sealed class ImportUsersCommandValidator : AbstractValidator<ImportUsersCommand>
{
    public ImportUsersCommandValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty()
            .WithMessage("Datoteka je prazna.")
            .MaximumLength(UserImportRules.MaxContentLength)
            .WithMessage("Datoteka je prevelika.");
    }
}
