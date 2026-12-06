using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Surveys;

public static class SurveyErrors
{
    public static readonly Error NoQuestions =
        Error.Validation("Survey.NoQuestions", "Anketa mora sadržavati najmanje 1 pitanje.");
}
