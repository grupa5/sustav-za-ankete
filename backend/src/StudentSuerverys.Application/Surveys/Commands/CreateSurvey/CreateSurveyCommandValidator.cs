using FluentValidation;
using StudentSuerverys.Application.Surveys.QuestionTypes;
using StudentSurveys.Core.Constants;

namespace StudentSuerverys.Application.Surveys.Commands.CreateSurvey;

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

        RuleFor(q => q)
            .Custom((question, context) =>
            {
                if (!Enum.IsDefined(question.Type))
                {
                    return;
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
