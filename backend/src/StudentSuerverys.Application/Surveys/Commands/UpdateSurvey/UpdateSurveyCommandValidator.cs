using FluentValidation;
using StudentSuerverys.Application.Surveys.Common;
using StudentSuerverys.Application.Surveys.QuestionTypes;

namespace StudentSuerverys.Application.Surveys.Commands.UpdateSurvey;

public sealed class UpdateSurveyCommandValidator : AbstractValidator<UpdateSurveyCommand>
{
    public UpdateSurveyCommandValidator(IQuestionTypeRulesProvider rulesProvider)
    {
        RuleFor(x => x.SurveyId).NotEmpty();

        Include(new SurveyContentValidator(rulesProvider));
    }
}
