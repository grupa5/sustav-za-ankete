using StudentSuerverys.Application.Surveys.Commands.CreateSurvey;
using StudentSuerverys.Application.Surveys.QuestionTypes;
using StudentSurveys.Core.Enums;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.Surveys;

public class QuestionTypeRulesTests
{
    private static string[] Failing(IQuestionTypeRules rules, QuestionInput input) =>
        rules.Validate(input).Select(v => v.PropertyName).ToArray();

    // ---------- choice (single and multiple) ----------

    [Theory]
    [InlineData(2)]
    [InlineData(20)]
    public void Choice_accepts_two_to_twenty_options(int count)
    {
        var options = Enumerable.Range(1, count).Select(i => $"Opcija {i}").ToArray();

        Assert.Empty(new SingleChoiceRules().Validate(TestSurveys.SingleChoice("Q", options)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(21)]
    public void Choice_rejects_too_few_or_too_many_options(int count)
    {
        var options = Enumerable.Range(1, count).Select(i => $"Opcija {i}").ToList();
        var input = new QuestionInput("Q", QuestionType.MultipleChoice, false, options, null);

        Assert.Contains(nameof(QuestionInput.Options), Failing(new MultipleChoiceRules(), input));
    }

    [Fact]
    public void Choice_rejects_empty_option()
    {
        Assert.Contains(nameof(QuestionInput.Options), Failing(new SingleChoiceRules(), TestSurveys.SingleChoice("Q", "A", " ")));
    }

    [Fact]
    public void Choice_rejects_duplicate_options_ignoring_case_and_spaces()
    {
        Assert.Contains(nameof(QuestionInput.Options), Failing(new SingleChoiceRules(), TestSurveys.SingleChoice("Q", "Da", " da ")));
    }

    [Fact]
    public void Choice_rejects_option_over_max_length()
    {
        Assert.Contains(nameof(QuestionInput.Options), Failing(new SingleChoiceRules(), TestSurveys.SingleChoice("Q", "A", new string('b', 201))));
    }

    [Fact]
    public void Choice_rejects_rating_scale()
    {
        var input = TestSurveys.SingleChoice() with { ScaleMax = 5 };

        Assert.Contains(nameof(QuestionInput.ScaleMax), Failing(new SingleChoiceRules(), input));
    }

    // ---------- text ----------

    [Fact]
    public void Text_accepts_question_without_settings()
    {
        Assert.Empty(new TextQuestionRules().Validate(TestSurveys.Text()));
    }

    [Fact]
    public void Text_accepts_empty_option_list()
    {
        Assert.Empty(new TextQuestionRules().Validate(TestSurveys.Text() with { Options = [] }));
    }

    [Fact]
    public void Text_rejects_options_and_scale()
    {
        var input = TestSurveys.Text() with { Options = ["A"], ScaleMax = 5 };

        Assert.Equal([nameof(QuestionInput.Options), nameof(QuestionInput.ScaleMax)], Failing(new TextQuestionRules(), input));
    }

    // ---------- rating ----------

    [Theory]
    [InlineData(5)]
    [InlineData(7)]
    [InlineData(10)]
    public void Rating_accepts_allowed_scales(int scale)
    {
        Assert.Empty(new RatingQuestionRules().Validate(TestSurveys.Rating(scale)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(100)]
    public void Rating_rejects_missing_or_unknown_scale(int? scale)
    {
        Assert.Contains(nameof(QuestionInput.ScaleMax), Failing(new RatingQuestionRules(), TestSurveys.Rating(scale)));
    }

    [Fact]
    public void Rating_rejects_options()
    {
        Assert.Contains(nameof(QuestionInput.Options), Failing(new RatingQuestionRules(), TestSurveys.Rating() with { Options = ["1"] }));
    }

    // ---------- provider ----------

    [Fact]
    public void Provider_finds_rules_for_every_registered_type()
    {
        IQuestionTypeRules[] all = [new SingleChoiceRules(), new MultipleChoiceRules(), new TextQuestionRules(), new RatingQuestionRules()];
        var provider = new QuestionTypeRulesProvider(all);

        foreach (var rules in all)
        {
            Assert.Same(rules, provider.Find(rules.Type));
        }
    }

    [Fact]
    public void Provider_returns_null_for_type_without_rules()
    {
        var provider = new QuestionTypeRulesProvider([new TextQuestionRules()]);

        Assert.Null(provider.Find(QuestionType.Rating));
    }

    [Fact]
    public void Provider_rejects_two_rules_for_the_same_type()
    {
        Assert.Throws<ArgumentException>(() => new QuestionTypeRulesProvider([new TextQuestionRules(), new TextQuestionRules()]));
    }
}
