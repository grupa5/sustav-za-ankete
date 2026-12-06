namespace StudentSurveys.Core.Constants;

public static class SurveyRules
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 1000;

    public const int MaxQuestions = 20;
    public const int QuestionTextMaxLength = 500;

    public const int MinChoiceOptions = 2;
    public const int MaxChoiceOptions = 20;
    public const int OptionTextMaxLength = 200;

    public static readonly IReadOnlyList<int> AllowedRatingScales = [5, 7, 10];
}
