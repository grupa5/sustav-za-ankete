using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StudentSuerverys.Application.Surveys.Commands.CreateSurvey;
using StudentSuerverys.Application.Surveys.QuestionTypes;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Enums;
using StudentSurveys.Infrastructure.Persistence;
using StudentSurveys.IntegrationTests.TestSupport;

namespace StudentSurveys.IntegrationTests.Surveys;

[Collection(ApiCollection.Name)]
public class CreateSurveyTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private static QuestionInput Choice(string text = "Koga podržavate?") =>
        new(text, QuestionType.SingleChoice, true, ["Kandidat A", "Kandidat B", "Kandidat C"], null);

    private static IReadOnlyList<QuestionInput> EveryType() =>
    [
        Choice(),
        new("Koje teme vas zanimaju?", QuestionType.MultipleChoice, false, ["AI", "Web"], null),
        new("Komentar", QuestionType.Text, false, null, null),
        new("Koliko ste zadovoljni?", QuestionType.Rating, true, null, 7),
    ];

    private static CreateSurveyCommand Command(
        SurveyStatus status = SurveyStatus.Active,
        IReadOnlyList<QuestionInput>? questions = null,
        string title = "Izbor predstavnika",
        string? description = "Opis ankete") =>
        new(title, description, status, questions ?? EveryType());

    private async Task<HttpResponseMessage> PostAsMemberAsync(CreateSurveyCommand command)
    {
        var (_, tokens) = await _client.RegisterMemberAndLoginAsync(factory);
        return await _client.SendAsync(SurveyRequests.Post(SurveyRequests.Url, command, tokens.AccessToken));
    }

    [Fact]
    public async Task Association_member_creates_survey_and_gets_201()
    {
        var (member, tokens) = await _client.RegisterMemberAndLoginAsync(factory);

        var response = await _client.SendAsync(SurveyRequests.Post(SurveyRequests.Url, Command(), tokens.AccessToken));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<CreateSurveyResponse>())!;
        Assert.Equal("Izbor predstavnika", body.Title);
        Assert.Equal(SurveyStatus.Active, body.Status);
        Assert.Equal(await factory.GetUserIdAsync(member.Email), body.OrganizerId);
        Assert.Equal(
            [QuestionType.SingleChoice, QuestionType.MultipleChoice, QuestionType.Text, QuestionType.Rating],
            body.Questions.Select(q => q.Type));
    }

    [Fact]
    public async Task Admin_creates_survey_and_gets_201()
    {
        var (_, tokens) = await _client.RegisterAdminAndLoginAsync(factory);

        var response = await _client.SendAsync(SurveyRequests.Post(SurveyRequests.Url, Command(), tokens.AccessToken));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Student_gets_403()
    {
        var (_, tokens) = await _client.RegisterAndLoginAsync();

        var response = await _client.SendAsync(SurveyRequests.Post(SurveyRequests.Url, Command(), tokens.AccessToken));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Without_token_returns_401()
    {
        var response = await _client.SendAsync(SurveyRequests.Post(SurveyRequests.Url, Command(), null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Survey_is_persisted_with_questions_and_options_in_order()
    {
        var response = await PostAsMemberAsync(Command());
        var id = (await response.Content.ReadFromJsonAsync<CreateSurveyResponse>())!.Id;

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var survey = await db.Surveys
            .Include(s => s.Questions).ThenInclude(q => q.Options)
            .SingleAsync(s => s.Id == id);
        var questions = survey.Questions.OrderBy(q => q.Order).ToList();
        Assert.Equal([1, 2, 3, 4], questions.Select(q => q.Order));
        Assert.Equal(["Kandidat A", "Kandidat B", "Kandidat C"], questions[0].Options.OrderBy(o => o.Order).Select(o => o.Text));
        Assert.Equal(7, questions[3].ScaleMax);
    }

    [Fact]
    public async Task Maximum_title_description_and_twenty_questions_are_accepted()
    {
        var questions = Enumerable.Range(1, SurveyRules.MaxQuestions).Select(i => Choice($"Pitanje {i}")).ToList();

        var response = await PostAsMemberAsync(Command(
            questions: questions,
            title: new string('t', SurveyRules.TitleMaxLength),
            description: new string('d', SurveyRules.DescriptionMaxLength)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(SurveyRules.MaxQuestions, (await response.Content.ReadFromJsonAsync<CreateSurveyResponse>())!.Questions.Count);
    }

    [Theory]
    [InlineData(SurveyStatus.Draft)]
    [InlineData(SurveyStatus.Template)]
    public async Task Draft_and_template_without_questions_are_accepted(SurveyStatus status)
    {
        var response = await PostAsMemberAsync(Command(status, questions: []));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Active_survey_without_questions_returns_400_no_questions()
    {
        var response = await PostAsMemberAsync(Command(SurveyStatus.Active, questions: []));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Survey.NoQuestions", (await response.Content.ReadFromJsonAsync<ProblemResponse>())!.Code);
    }

    [Fact]
    public async Task Title_over_max_length_returns_400()
    {
        var response = await PostAsMemberAsync(Command(title: new string('t', SurveyRules.TitleMaxLength + 1)));

        await AssertValidationErrorAsync(response, "title");
    }

    [Fact]
    public async Task Description_over_max_length_returns_400()
    {
        var response = await PostAsMemberAsync(Command(description: new string('d', SurveyRules.DescriptionMaxLength + 1)));

        await AssertValidationErrorAsync(response, "description");
    }

    [Fact]
    public async Task Twenty_one_questions_return_400()
    {
        var questions = Enumerable.Range(1, SurveyRules.MaxQuestions + 1).Select(i => Choice($"Pitanje {i}")).ToList();

        var response = await PostAsMemberAsync(Command(questions: questions));

        await AssertValidationErrorAsync(response, "questions");
    }

    [Fact]
    public async Task Invalid_question_settings_are_reported_per_question()
    {
        var questions = new[]
        {
            Choice(),
            new QuestionInput("Ocjena", QuestionType.Rating, true, null, 4),
        };

        var response = await PostAsMemberAsync(Command(questions: questions));

        await AssertValidationErrorAsync(response, "questions[1].ScaleMax");
    }

    [Fact]
    public async Task Invalid_request_saves_nothing()
    {
        var title = $"Neispravna {Guid.NewGuid():N}";

        await PostAsMemberAsync(Command(title: title, questions: [new QuestionInput("Q", QuestionType.SingleChoice, true, ["Samo jedna"], null)]));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.False(await db.Surveys.AnyAsync(s => s.Title == title));
    }

    private static async Task AssertValidationErrorAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = (await response.Content.ReadFromJsonAsync<ProblemResponse>())!;
        Assert.NotNull(problem.Errors);
        Assert.Contains(field, problem.Errors.Keys);
    }
}
