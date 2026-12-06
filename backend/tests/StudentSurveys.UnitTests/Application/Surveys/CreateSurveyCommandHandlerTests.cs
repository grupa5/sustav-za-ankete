using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Surveys;
using StudentSuerverys.Application.Surveys.Commands.CreateSurvey;
using StudentSurveys.Core.Enums;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.Surveys;

// SOLID – D (Dependency Inversion) – dokaz testom: handler ovisi samo o IDbContext i ICurrentUser,
// pa ga testiramo s InMemory bazom i FakeCurrentUser – bez PostgreSQL-a, HTTP-a i JWT-a.
public class CreateSurveyCommandHandlerTests : IDisposable
{
    private readonly HandlerTestContext _context = new();

    private CreateSurveyCommandHandler Handler(Guid? userId) =>
        new(_context.Db, new FakeCurrentUser(userId));

    [Fact]
    public async Task Saves_active_survey_with_questions_and_options_in_order()
    {
        var organizer = TestUsers.Admin();
        await _context.SeedAsync(organizer);

        var result = await Handler(organizer.Id).Handle(TestSurveys.Command(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var survey = await _context.Db.Surveys
            .Include(s => s.Questions).ThenInclude(q => q.Options)
            .SingleAsync();
        Assert.Equal(result.Value.Id, survey.Id);
        Assert.Equal(organizer.Id, survey.OrganizerId);
        Assert.Equal(SurveyStatus.Active, survey.Status);
        Assert.Equal(
            [QuestionType.SingleChoice, QuestionType.MultipleChoice, QuestionType.Text, QuestionType.Rating],
            survey.Questions.OrderBy(q => q.Order).Select(q => q.Type));
        var choice = survey.Questions.Single(q => q.Order == 1);
        Assert.Equal(["Kandidat A", "Kandidat B"], choice.Options.OrderBy(o => o.Order).Select(o => o.Text));
        Assert.Equal(5, survey.Questions.Single(q => q.Type == QuestionType.Rating).ScaleMax);
    }

    [Fact]
    public async Task Response_contains_the_saved_survey()
    {
        var organizer = TestUsers.Admin();
        await _context.SeedAsync(organizer);

        var result = await Handler(organizer.Id).Handle(TestSurveys.Command(), CancellationToken.None);

        var response = result.Value;
        Assert.Equal("Izbor predstavnika studenata", response.Title);
        Assert.Equal([1, 2, 3, 4], response.Questions.Select(q => q.Order));
        Assert.Equal(["Kandidat A", "Kandidat B"], response.Questions[0].Options);
        Assert.Empty(response.Questions[2].Options);
    }

    [Theory]
    [InlineData(SurveyStatus.Draft)]
    [InlineData(SurveyStatus.Template)]
    public async Task Draft_and_template_can_be_saved_without_questions(SurveyStatus status)
    {
        var organizer = TestUsers.Admin();
        await _context.SeedAsync(organizer);

        var result = await Handler(organizer.Id).Handle(TestSurveys.Command(status, questions: []), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(status, (await _context.Db.Surveys.SingleAsync()).Status);
    }

    [Fact]
    public async Task Active_survey_without_questions_returns_error_and_saves_nothing()
    {
        var organizer = TestUsers.Admin();
        await _context.SeedAsync(organizer);

        var result = await Handler(organizer.Id).Handle(
            TestSurveys.Command(SurveyStatus.Active, questions: []), CancellationToken.None);

        Assert.Equal(SurveyErrors.NoQuestions, result.Error);
        Assert.Equal("Anketa mora sadržavati najmanje 1 pitanje.", result.Error.Message);
        Assert.False(await _context.Db.Surveys.AnyAsync());
    }

    [Fact]
    public async Task Without_signed_in_user_returns_not_authenticated()
    {
        var result = await Handler(null).Handle(TestSurveys.Command(), CancellationToken.None);

        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
        Assert.False(await _context.Db.Surveys.AnyAsync());
    }

    public void Dispose() => _context.Dispose();
}
