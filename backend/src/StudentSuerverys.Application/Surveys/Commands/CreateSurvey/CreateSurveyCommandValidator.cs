using FluentValidation;
using StudentSuerverys.Application.Surveys.Common;
using StudentSuerverys.Application.Surveys.QuestionTypes;

namespace StudentSuerverys.Application.Surveys.Commands.CreateSurvey;

public sealed class CreateSurveyCommandValidator : AbstractValidator<CreateSurveyCommand>
{
    public CreateSurveyCommandValidator(IQuestionTypeRulesProvider rulesProvider)
    {
        Include(new SurveyContentValidator(rulesProvider));
    }
}
