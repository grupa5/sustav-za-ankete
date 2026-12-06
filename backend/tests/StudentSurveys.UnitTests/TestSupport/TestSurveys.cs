using StudentSuerverys.Application.Surveys.Commands.CreateSurvey;
using StudentSuerverys.Application.Surveys.Common;
using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;

namespace StudentSurveys.UnitTests.TestSupport;

public static class TestSurveys
{
    public static QuestionInput SingleChoice(string text = "Koga podržavate?", params string[] options) =>
        new(text, QuestionType.SingleChoice, true, options.Length > 0 ? options : ["Kandidat A", "Kandidat B"], null);

    public static QuestionInput MultipleChoice(params string[] options) =>
        new("Koje teme vas zanimaju?", QuestionType.MultipleChoice, false, options.Length > 0 ? options : ["AI", "Web"], null);

    public static QuestionInput Text(string text = "Komentar") =>
        new(text, QuestionType.Text, false, null, null);

    public static QuestionInput Rating(int? scaleMax = 5) =>
        new("Koliko ste zadovoljni?", QuestionType.Rating, true, null, scaleMax);

    /** One valid question of every type. */
    public static IReadOnlyList<QuestionInput> OneOfEachType() =>
        [SingleChoice(), MultipleChoice(), Text(), Rating()];

    public static CreateSurveyCommand Command(
        SurveyStatus status = SurveyStatus.Active,
        IReadOnlyList<QuestionInput>? questions = null,
        string title = "Izbor predstavnika studenata",
        string? description = "Glasanje za predstavnika u Studentskom zboru.") =>
        new(title, description, status, questions ?? OneOfEachType());

    public static Question QuestionEntity(int order = 1) =>
        Question.Create(order, $"Pitanje {order}", QuestionType.Text, false, [], null);

    public static IReadOnlyList<Question> QuestionEntities(int count) =>
        Enumerable.Range(1, count).Select(QuestionEntity).ToList();
}
