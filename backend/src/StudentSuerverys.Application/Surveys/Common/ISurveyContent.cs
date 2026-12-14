using StudentSuerverys.Application.Surveys.QuestionTypes;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.Common;

public interface ISurveyContent
{
    string Title { get; }

    string? Description { get; }

    SurveyStatus Status { get; }

    IReadOnlyList<QuestionInput> Questions { get; }
}
