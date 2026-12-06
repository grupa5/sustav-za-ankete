using FluentValidation.Results;
using StudentSuerverys.Application.Surveys.Commands.CreateSurvey;
using StudentSuerverys.Application.Surveys.Common;
using StudentSuerverys.Application.Surveys.QuestionTypes;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Enums;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.Surveys;

public class CreateSurveyCommandValidatorTests
{
    private static readonly IQuestionTypeRules[] RealRules =
        [new SingleChoiceRules(), new MultipleChoiceRules(), new TextQuestionRules(), new RatingQuestionRules()];

    private static CreateSurveyCommandValidator Validator(params IQuestionTypeRules[] rules) =>
        new(new QuestionTypeRulesProvider(rules.Length > 0 ? rules : RealRules));

    private static ValidationResult Validate(CreateSurveyCommand command, params IQuestionTypeRules[] rules) =>
        Validator(rules).Validate(command);

    private static IReadOnlyList<QuestionInput> TextQuestions(int count) =>
        Enumerable.Range(1, count).Select(i => TestSurveys.Text($"Pitanje {i}")).ToList();

    [Fact]
    public void Valid_command_with_every_question_type_passes()
    {
        Assert.True(Validate(TestSurveys.Command()).IsValid);
    }

    [Fact]
    public void Title_of_200_characters_passes()
    {
        Assert.True(Validate(TestSurveys.Command(title: new string('a', SurveyRules.TitleMaxLength))).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_title_fails(string title)
    {
        AssertFailsOn(Validate(TestSurveys.Command(title: title)), nameof(CreateSurveyCommand.Title));
    }

    [Fact]
    public void Title_of_201_characters_fails()
    {
        AssertFailsOn(
            Validate(TestSurveys.Command(title: new string('a', SurveyRules.TitleMaxLength + 1))),
            nameof(CreateSurveyCommand.Title));
    }

    [Fact]
    public void Description_of_1000_characters_passes()
    {
        Assert.True(Validate(TestSurveys.Command(description: new string('d', SurveyRules.DescriptionMaxLength))).IsValid);
    }

    [Fact]
    public void Description_of_1001_characters_fails()
    {
        AssertFailsOn(
            Validate(TestSurveys.Command(description: new string('d', SurveyRules.DescriptionMaxLength + 1))),
            nameof(CreateSurveyCommand.Description));
    }

    [Fact]
    public void Missing_description_passes()
    {
        Assert.True(Validate(TestSurveys.Command(description: null)).IsValid);
    }

    [Fact]
    public void Twenty_questions_pass()
    {
        Assert.True(Validate(TestSurveys.Command(questions: TextQuestions(SurveyRules.MaxQuestions))).IsValid);
    }

    [Fact]
    public void Twenty_one_questions_fail()
    {
        AssertFailsOn(
            Validate(TestSurveys.Command(questions: TextQuestions(SurveyRules.MaxQuestions + 1))),
            nameof(CreateSurveyCommand.Questions));
    }

    [Fact]
    public void Unknown_status_fails()
    {
        AssertFailsOn(Validate(TestSurveys.Command(status: (SurveyStatus)99)), nameof(CreateSurveyCommand.Status));
    }

    [Fact]
    public void Empty_question_text_fails_on_that_question()
    {
        var questions = new[] { TestSurveys.Text(), TestSurveys.Text(" ") };

        AssertFailsOn(Validate(TestSurveys.Command(questions: questions)), "Questions[1].Text");
    }

    [Fact]
    public void Question_text_over_500_characters_fails()
    {
        var questions = new[] { TestSurveys.Text(new string('q', SurveyRules.QuestionTextMaxLength + 1)) };

        AssertFailsOn(Validate(TestSurveys.Command(questions: questions)), "Questions[0].Text");
    }

    [Fact]
    public void Violations_of_type_rules_are_reported_on_the_right_question()
    {
        var questions = new[] { TestSurveys.Text(), TestSurveys.Rating(scaleMax: 4) };

        AssertFailsOn(Validate(TestSurveys.Command(questions: questions)), "Questions[1].ScaleMax");
    }

    [Fact]
    public void Unknown_question_type_fails()
    {
        var questions = new[] { new QuestionInput("Q", (QuestionType)99, false, null, null) };

        AssertFailsOn(Validate(TestSurveys.Command(questions: questions)), "Questions[0].Type");
    }

    [Fact]
    public void Type_without_registered_rules_fails_instead_of_passing_silently()
    {
        var questions = new[] { TestSurveys.Rating() };

        var result = Validate(TestSurveys.Command(questions: questions), new TextQuestionRules());

        AssertFailsOn(result, "Questions[0].Type");
    }

    // SOLID – D (Dependency Inversion) – dokaz testom: validator ne stvara pravila sam nego ih dobiva
    // kroz IQuestionTypeRulesProvider, pa mu možemo podmetnuti LAŽNO pravilo. Validator mora prenijeti
    // točno ono što pravilo vrati – bez ikakvog znanja o tome o kojem se tipu radi.
    [Fact]
    public void Validator_reports_whatever_the_injected_rule_returns()
    {
        var fake = new AlwaysFailingTextRules("Fake rule says no.");

        var result = Validate(TestSurveys.Command(questions: [TestSurveys.Text()]), fake);

        var error = Assert.Single(result.Errors);
        Assert.Equal("Questions[0].Options", error.PropertyName);
        Assert.Equal("Fake rule says no.", error.ErrorMessage);
        Assert.Equal(1, fake.Calls);
    }

    private sealed class AlwaysFailingTextRules(string message) : IQuestionTypeRules
    {
        public int Calls { get; private set; }

        public QuestionType Type => QuestionType.Text;

        public IReadOnlyList<QuestionRuleViolation> Validate(QuestionInput question)
        {
            Calls++;
            return [new QuestionRuleViolation(nameof(QuestionInput.Options), message)];
        }
    }

    private static void AssertFailsOn(ValidationResult result, string propertyName)
    {
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == propertyName);
    }
}
