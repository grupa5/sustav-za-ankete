using StudentSuerverys.Application.Surveys.Building;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Enums;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.Surveys;

public class SurveyBuilderTests
{
    private static readonly Guid OrganizerId = Guid.NewGuid();

    [Fact]
    public void Builds_survey_with_questions_numbered_in_order()
    {
        var survey = SurveyBuilder.For(OrganizerId)
            .WithTitle("  Izbori  ")
            .WithDescription("Opis")
            .WithStatus(SurveyStatus.Active)
            .AddQuestion(TestSurveys.SingleChoice())
            .AddQuestion(TestSurveys.Rating(7))
            .Build();

        Assert.Equal("Izbori", survey.Title);
        Assert.Equal(SurveyStatus.Active, survey.Status);
        Assert.Equal([1, 2], survey.Questions.Select(q => q.Order));
        Assert.Equal(7, survey.Questions.Last().ScaleMax);
    }

    [Fact]
    public void Default_status_is_draft()
    {
        var survey = SurveyBuilder.For(OrganizerId).WithTitle("Nacrt").Build();

        Assert.Equal(SurveyStatus.Draft, survey.Status);
        Assert.Empty(survey.Questions);
    }

    [Fact]
    public void Copy_is_a_new_draft_with_the_same_questions_and_options()
    {
        var source = SurveyBuilder.For(OrganizerId)
            .WithTitle("Izbori")
            .WithDescription("Opis")
            .WithStatus(SurveyStatus.Active)
            .WithQuestions(TestSurveys.OneOfEachType())
            .Build();

        var copy = SurveyBuilder.CopyOf(source).Build();

        Assert.NotEqual(source.Id, copy.Id);
        Assert.Equal("Izbori (kopija)", copy.Title);
        Assert.Equal("Opis", copy.Description);
        Assert.Equal(SurveyStatus.Draft, copy.Status);
        Assert.Equal(OrganizerId, copy.OrganizerId);
        Assert.Equal(source.Questions.Select(q => (q.Order, q.Text, q.Type)), copy.Questions.Select(q => (q.Order, q.Text, q.Type)));
        Assert.Equal(
            source.Questions.First().Options.Select(o => o.Text),
            copy.Questions.First().Options.Select(o => o.Text));
        Assert.DoesNotContain(copy.Questions, q => source.Questions.Any(s => s.Id == q.Id));
    }

    [Fact]
    public void Copy_title_is_shortened_to_fit_the_maximum_length()
    {
        var source = SurveyBuilder.For(OrganizerId).WithTitle(new string('t', SurveyRules.TitleMaxLength)).Build();

        var copy = SurveyBuilder.CopyOf(source).Build();

        Assert.Equal(SurveyRules.TitleMaxLength, copy.Title.Length);
        Assert.EndsWith(SurveyBuilder.CopySuffix, copy.Title);
    }

    [Fact]
    public void ApplyTo_replaces_content_of_an_existing_draft()
    {
        var survey = SurveyBuilder.For(OrganizerId).WithTitle("Stari").WithQuestions(TestSurveys.OneOfEachType()).Build();

        SurveyBuilder.For(OrganizerId)
            .WithTitle("Novi")
            .WithStatus(SurveyStatus.Template)
            .AddQuestion(TestSurveys.Text("Jedino pitanje"))
            .ApplyTo(survey);

        Assert.Equal("Novi", survey.Title);
        Assert.Equal(SurveyStatus.Template, survey.Status);
        Assert.Equal("Jedino pitanje", Assert.Single(survey.Questions).Text);
    }
}
