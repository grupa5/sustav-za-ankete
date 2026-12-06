using FluentValidation;
using StudentSuerverys.Application.Surveys.Common;
using StudentSuerverys.Application.Surveys.QuestionTypes;
using StudentSurveys.Core.Constants;

namespace StudentSuerverys.Application.Surveys.Commands.CreateSurvey;

// SOLID – S (Single Responsibility): validator provjerava samo OBLIK zahtjeva (duljine,
// broj pitanja, dopuštene vrijednosti). Ne sprema ništa i ne zna tko je korisnik.
// SOLID – D (Dependency Inversion): pravila po tipu pitanja dobiva kroz apstrakciju
// IQuestionTypeRulesProvider (konstruktor, DI) – ne stvara sam "new RatingQuestionRules()".
public sealed class CreateSurveyCommandValidator : AbstractValidator<CreateSurveyCommand>
{
    public CreateSurveyCommandValidator(IQuestionTypeRulesProvider rulesProvider)
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(SurveyRules.TitleMaxLength);

        RuleFor(x => x.Description)
            .MaximumLength(SurveyRules.DescriptionMaxLength);

        RuleFor(x => x.Status)
            .IsInEnum();

        RuleFor(x => x.Questions)
            .NotNull()
            .Must(questions => questions is null || questions.Count <= SurveyRules.MaxQuestions)
            .WithMessage($"A survey can have at most {SurveyRules.MaxQuestions} questions.");

        RuleForEach(x => x.Questions)
            .SetValidator(new QuestionInputValidator(rulesProvider));
    }
}

public sealed class QuestionInputValidator : AbstractValidator<QuestionInput>
{
    public QuestionInputValidator(IQuestionTypeRulesProvider rulesProvider)
    {
        RuleFor(q => q.Text)
            .NotEmpty()
            .MaximumLength(SurveyRules.QuestionTextMaxLength);

        RuleFor(q => q.Type)
            .IsInEnum();

        // SOLID – O (Open/Closed): ovdje NEMA switch-a po tipu pitanja. Validator samo pita
        // providera za pravila danog tipa i prenosi njihove povrede – novi tip ne mijenja ovaj kod.
        // SOLID – L (Liskov Substitution): s bilo kojom implementacijom postupa se jednako.
        RuleFor(q => q)
            .Custom((question, context) =>
            {
                if (!Enum.IsDefined(question.Type))
                {
                    return; // already reported by the IsInEnum rule above
                }

                var rules = rulesProvider.Find(question.Type);
                if (rules is null)
                {
                    context.AddFailure(nameof(QuestionInput.Type), $"Question type '{question.Type}' is not supported.");
                    return;
                }

                foreach (var violation in rules.Validate(question))
                {
                    context.AddFailure(violation.PropertyName, violation.Message);
                }
            });
    }
}
