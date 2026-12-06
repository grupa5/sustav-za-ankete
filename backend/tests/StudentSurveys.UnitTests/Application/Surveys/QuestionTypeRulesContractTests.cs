using StudentSuerverys.Application.Surveys.Commands.CreateSurvey;
using StudentSuerverys.Application.Surveys.QuestionTypes;
using StudentSurveys.Core.Enums;

namespace StudentSurveys.UnitTests.Application.Surveys;

public class QuestionTypeRulesContractTests
{
    public static TheoryData<IQuestionTypeRules> AllRules() =>
    [
        new SingleChoiceRules(),
        new MultipleChoiceRules(),
        new TextQuestionRules(),
        new RatingQuestionRules(),
    ];

    public static IEnumerable<QuestionInput> AwkwardInputs(QuestionType type) =>
    [
        new("Q", type, false, null, null),
        new("Q", type, false, [], null),
        new("Q", type, false, ["", "  "], null),
        new("Q", type, false, ["a"], 0),
        new("Q", type, false, ["a", "a", "a"], 3),
        new("Q", type, false, [new string('o', 500), "b"], -1),
        new("Q", type, true, null, 10),
    ];

    [Theory]
    [MemberData(nameof(AllRules))]
    public void Never_throws_for_invalid_input(IQuestionTypeRules rules)
    {
        foreach (var input in AwkwardInputs(rules.Type))
        {
            var exception = Record.Exception(() => rules.Validate(input));
            Assert.Null(exception);
        }
    }

    [Theory]
    [MemberData(nameof(AllRules))]
    public void Reports_violations_with_a_property_name_and_message(IQuestionTypeRules rules)
    {
        foreach (var violation in AwkwardInputs(rules.Type).SelectMany(rules.Validate))
        {
            Assert.False(string.IsNullOrWhiteSpace(violation.PropertyName));
            Assert.False(string.IsNullOrWhiteSpace(violation.Message));
        }
    }

    [Theory]
    [MemberData(nameof(AllRules))]
    public void Does_not_change_the_question(IQuestionTypeRules rules)
    {
        var options = new List<string> { " a ", "b" };
        var input = new QuestionInput("Q", rules.Type, true, options, 7);

        rules.Validate(input);

        Assert.Equal([" a ", "b"], options);
        Assert.Equal(new QuestionInput("Q", rules.Type, true, options, 7), input);
    }

    [Theory]
    [MemberData(nameof(AllRules))]
    public void Accepts_a_valid_question_of_its_own_type(IQuestionTypeRules rules)
    {
        var valid = rules.Type switch
        {
            QuestionType.SingleChoice or QuestionType.MultipleChoice => new QuestionInput("Q", rules.Type, true, ["A", "B"], null),
            QuestionType.Rating => new QuestionInput("Q", rules.Type, true, null, 5),
            _ => new QuestionInput("Q", rules.Type, true, null, null),
        };

        Assert.Empty(rules.Validate(valid));
    }

    [Fact]
    public void Choice_subclasses_behave_exactly_like_their_base_class()
    {
        ChoiceQuestionRules single = new SingleChoiceRules();
        ChoiceQuestionRules multiple = new MultipleChoiceRules();

        foreach (var input in AwkwardInputs(QuestionType.SingleChoice))
        {
            Assert.Equal(
                single.Validate(input).Select(v => v.Message),
                multiple.Validate(input with { Type = QuestionType.MultipleChoice }).Select(v => v.Message));
        }
    }
}
