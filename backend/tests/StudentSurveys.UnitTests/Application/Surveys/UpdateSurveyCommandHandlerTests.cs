using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Surveys;
using StudentSuerverys.Application.Surveys.Building;
using StudentSuerverys.Application.Surveys.Commands.UpdateSurvey;
using StudentSuerverys.Application.Surveys.QuestionTypes;
using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.Surveys;

public class UpdateSurveyCommandHandlerTests : IDisposable
{
    private readonly HandlerTestContext _context = new();

    private UpdateSurveyCommandHandler Handler(Guid? userId) =>
        new(_context.Db, new FakeCurrentUser(userId), _context.Audit);

    private static Survey Existing(Guid organizerId, SurveyStatus status = SurveyStatus.Draft) =>
        SurveyBuilder.For(organizerId)
            .WithTitle("Stari naslov")
            .WithStatus(status)
            .WithQuestions(TestSurveys.OneOfEachType())
            .Build();

    private static UpdateSurveyCommand Command(
        Guid surveyId,
        SurveyStatus status = SurveyStatus.Draft,
        IReadOnlyList<QuestionInput>? questions = null) =>
        new(surveyId, "Novi naslov", "Novi opis", status, questions ?? [TestSurveys.Text("Novo pitanje")]);

    [Theory]
    [InlineData(SurveyStatus.Draft)]
    [InlineData(SurveyStatus.Template)]
    public async Task Organizer_updates_draft_or_template(SurveyStatus status)
    {
        var organizer = TestUsers.Admin();
        var survey = Existing(organizer.Id, status);
        await _context.SeedAsync(organizer, survey);

        var result = await Handler(organizer.Id).Handle(Command(survey.Id, status), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var saved = await _context.Db.Surveys.Include(s => s.Questions).SingleAsync();
        Assert.Equal("Novi naslov", saved.Title);
        Assert.Equal("Novi opis", saved.Description);
        Assert.Equal("Novo pitanje", Assert.Single(saved.Questions).Text);
        Assert.Equal("Novi naslov", result.Value.Title);
    }

    [Fact]
    public async Task Draft_can_be_published_by_update()
    {
        var organizer = TestUsers.Admin();
        var survey = Existing(organizer.Id);
        await _context.SeedAsync(organizer, survey);

        var result = await Handler(organizer.Id).Handle(Command(survey.Id, SurveyStatus.Active), CancellationToken.None);

        Assert.Equal(SurveyStatus.Active, result.Value.Status);
    }

    [Fact]
    public async Task Active_survey_cannot_be_edited()
    {
        var organizer = TestUsers.Admin();
        var survey = Existing(organizer.Id, SurveyStatus.Active);
        await _context.SeedAsync(organizer, survey);

        var result = await Handler(organizer.Id).Handle(Command(survey.Id), CancellationToken.None);

        Assert.Equal(SurveyErrors.NotEditable, result.Error);
        Assert.Equal("Stari naslov", (await _context.Db.Surveys.SingleAsync()).Title);
        Assert.Empty(_context.Audit.Entries);
    }

    [Fact]
    public async Task Other_users_survey_returns_not_owner()
    {
        var organizer = TestUsers.Admin();
        var other = TestUsers.Admin("drugi@algebra.hr", "drugi");
        var survey = Existing(organizer.Id);
        await _context.SeedAsync(organizer, other, survey);

        var result = await Handler(other.Id).Handle(Command(survey.Id), CancellationToken.None);

        Assert.Equal(SurveyErrors.NotOwner, result.Error);
    }

    [Fact]
    public async Task Unknown_survey_returns_not_found()
    {
        var organizer = TestUsers.Admin();
        await _context.SeedAsync(organizer);

        var result = await Handler(organizer.Id).Handle(Command(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(SurveyErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task Without_user_returns_not_authenticated()
    {
        var result = await Handler(null).Handle(Command(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
    }

    [Fact]
    public async Task Publishing_without_questions_returns_no_questions()
    {
        var organizer = TestUsers.Admin();
        var survey = Existing(organizer.Id);
        await _context.SeedAsync(organizer, survey);

        var result = await Handler(organizer.Id).Handle(Command(survey.Id, SurveyStatus.Active, []), CancellationToken.None);

        Assert.Equal(SurveyErrors.NoQuestions, result.Error);
    }

    [Fact]
    public async Task Update_is_written_to_audit_log()
    {
        var organizer = TestUsers.Admin();
        var survey = Existing(organizer.Id);
        await _context.SeedAsync(organizer, survey);

        await Handler(organizer.Id).Handle(Command(survey.Id), CancellationToken.None);

        var entry = Assert.Single(_context.Audit.Entries);
        Assert.Equal(AuditAction.SurveyUpdated, entry.Action);
        Assert.Equal(survey.Id, entry.TargetId);
        Assert.Equal("Uređena anketa „Novi naslov” (nacrt, 1 pitanje).", entry.Description);
    }

    public void Dispose() => _context.Dispose();
}
