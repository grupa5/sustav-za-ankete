using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;
using StudentSurveys.Core.Exceptions;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Domain;

public class SurveyTests
{
    private static readonly Guid OrganizerId = Guid.CreateVersion7();

    private static Survey Create(
        string title = "Anketa",
        string? description = null,
        SurveyStatus status = SurveyStatus.Draft,
        int questions = 1) =>
        Survey.Create(OrganizerId, title, description, status, TestSurveys.QuestionEntities(questions));

    [Fact]
    public void Creates_survey_with_trimmed_title_and_description()
    {
        var survey = Create(title: "  Izbori  ", description: "  Opis  ", status: SurveyStatus.Active, questions: 2);

        Assert.Equal("Izbori", survey.Title);
        Assert.Equal("Opis", survey.Description);
        Assert.Equal(SurveyStatus.Active, survey.Status);
        Assert.Equal(OrganizerId, survey.OrganizerId);
        Assert.Equal([1, 2], survey.Questions.Select(q => q.Order));
    }

    [Fact]
    public void Title_of_max_length_is_allowed()
    {
        Assert.Equal(SurveyRules.TitleMaxLength, Create(title: new string('a', SurveyRules.TitleMaxLength)).Title.Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_title_is_rejected(string title)
    {
        Assert.Throws<DomainException>(() => Create(title: title));
    }

    [Fact]
    public void Title_over_max_length_is_rejected()
    {
        Assert.Throws<DomainException>(() => Create(title: new string('a', SurveyRules.TitleMaxLength + 1)));
    }

    [Fact]
    public void Description_of_max_length_is_allowed()
    {
        var description = new string('d', SurveyRules.DescriptionMaxLength);

        Assert.Equal(description, Create(description: description).Description);
    }

    [Fact]
    public void Description_over_max_length_is_rejected()
    {
        Assert.Throws<DomainException>(() => Create(description: new string('d', SurveyRules.DescriptionMaxLength + 1)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_description_is_stored_as_null(string? description)
    {
        Assert.Null(Create(description: description).Description);
    }

    [Fact]
    public void Twenty_questions_are_allowed()
    {
        Assert.Equal(SurveyRules.MaxQuestions, Create(questions: SurveyRules.MaxQuestions).Questions.Count);
    }

    [Fact]
    public void More_than_twenty_questions_are_rejected()
    {
        Assert.Throws<DomainException>(() => Create(questions: SurveyRules.MaxQuestions + 1));
    }

    [Fact]
    public void Active_survey_without_questions_is_rejected()
    {
        Assert.Throws<DomainException>(() => Create(status: SurveyStatus.Active, questions: 0));
    }

    [Theory]
    [InlineData(SurveyStatus.Draft)]
    [InlineData(SurveyStatus.Template)]
    public void Draft_and_template_may_have_no_questions(SurveyStatus status)
    {
        Assert.Empty(Create(status: status, questions: 0).Questions);
    }

    [Fact]
    public void Empty_organizer_is_rejected()
    {
        Assert.Throws<DomainException>(() =>
            Survey.Create(Guid.Empty, "Anketa", null, SurveyStatus.Draft, []));
    }

    [Fact]
    public void Question_keeps_options_in_order_and_trims_them()
    {
        var question = Question.Create(1, " Koga? ", QuestionType.SingleChoice, true, [" A ", "B"], null);

        Assert.Equal("Koga?", question.Text);
        Assert.Equal(["A", "B"], question.Options.OrderBy(o => o.Order).Select(o => o.Text));
    }

    [Fact]
    public void Question_text_over_max_length_is_rejected()
    {
        Assert.Throws<DomainException>(() => Question.Create(
            1, new string('q', SurveyRules.QuestionTextMaxLength + 1), QuestionType.Text, false, [], null));
    }

    [Fact]
    public void Question_with_more_than_max_options_is_rejected()
    {
        var options = Enumerable.Range(1, SurveyRules.MaxChoiceOptions + 1).Select(i => $"Opcija {i}").ToList();

        Assert.Throws<DomainException>(() => Question.Create(1, "Q", QuestionType.MultipleChoice, false, options, null));
    }

    [Theory]
    [InlineData(SurveyStatus.Draft, true)]
    [InlineData(SurveyStatus.Template, true)]
    [InlineData(SurveyStatus.Active, false)]
    public void Only_draft_and_template_are_editable(SurveyStatus status, bool editable)
    {
        Assert.Equal(editable, Create(status: status).IsEditable);
    }

    [Fact]
    public void Update_replaces_title_description_status_and_questions()
    {
        var survey = Create(questions: 3);

        survey.Update(" Novi ", " Opis ", SurveyStatus.Active, TestSurveys.QuestionEntities(1));

        Assert.Equal("Novi", survey.Title);
        Assert.Equal("Opis", survey.Description);
        Assert.Equal(SurveyStatus.Active, survey.Status);
        Assert.Single(survey.Questions);
    }

    [Fact]
    public void Active_survey_cannot_be_updated()
    {
        var survey = Create(status: SurveyStatus.Active);

        Assert.Throws<DomainException>(() =>
            survey.Update("Novi", null, SurveyStatus.Active, TestSurveys.QuestionEntities(1)));
    }

    [Fact]
    public void Update_to_active_without_questions_is_rejected()
    {
        var survey = Create();

        Assert.Throws<DomainException>(() => survey.Update("Novi", null, SurveyStatus.Active, []));
    }
}
