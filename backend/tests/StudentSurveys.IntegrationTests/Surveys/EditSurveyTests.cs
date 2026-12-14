using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StudentSuerverys.Application.Surveys.Commands.CreateSurvey;
using StudentSuerverys.Application.Surveys.Commands.UpdateSurvey;
using StudentSuerverys.Application.Surveys.Common;
using StudentSuerverys.Application.Surveys.Queries.GetMySurveys;
using StudentSuerverys.Application.Surveys.QuestionTypes;
using StudentSurveys.Core.Enums;
using StudentSurveys.Infrastructure.Persistence;
using StudentSurveys.IntegrationTests.TestSupport;

namespace StudentSurveys.IntegrationTests.Surveys;

[Collection(ApiCollection.Name)]
public class EditSurveyTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private static QuestionInput Choice(string text = "Koga podržavate?") =>
        new(text, QuestionType.SingleChoice, true, ["Kandidat A", "Kandidat B"], null);

    private static string SurveyUrl(Guid id) => $"{SurveyRequests.Url}/{id}";

    private async Task<string> MemberTokenAsync() => (await _client.RegisterMemberAndLoginAsync(factory)).Tokens.AccessToken;

    private async Task<Guid> CreateAsync(string token, SurveyStatus status = SurveyStatus.Draft, string title = "Izbori")
    {
        var command = new CreateSurveyCommand(title, "Opis", status, [Choice(), new("Komentar", QuestionType.Text, false, null, null)]);
        var response = await _client.SendAsync(SurveyRequests.Post(SurveyRequests.Url, command, token));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreateSurveyResponse>())!.Id;
    }

    private static UpdateSurveyRequest Update(SurveyStatus status = SurveyStatus.Draft, params QuestionInput[] questions) =>
        new("Novi naslov", "Novi opis", status, questions.Length > 0 ? questions : [Choice("Novo pitanje")]);

    [Fact]
    public async Task Organizer_updates_draft_and_questions_are_replaced_in_database()
    {
        var token = await MemberTokenAsync();
        var id = await CreateAsync(token);

        var response = await _client.SendAsync(ApiClient.Put(SurveyUrl(id),
            Update(SurveyStatus.Template, Choice("Prvo"), new("Ocjena", QuestionType.Rating, true, null, 5), Choice("Treće")), token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<SurveyResponse>())!;
        Assert.Equal(SurveyStatus.Template, body.Status);
        Assert.NotNull(body.UpdatedAt);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var survey = await db.Surveys.Include(s => s.Questions).ThenInclude(q => q.Options).SingleAsync(s => s.Id == id);
        Assert.Equal("Novi naslov", survey.Title);
        Assert.Equal(["Prvo", "Ocjena", "Treće"], survey.Questions.OrderBy(q => q.Order).Select(q => q.Text));
        Assert.Equal(4, survey.Questions.Sum(q => q.Options.Count));
    }

    [Fact]
    public async Task Draft_is_published_by_update()
    {
        var token = await MemberTokenAsync();
        var id = await CreateAsync(token);

        var response = await _client.SendAsync(ApiClient.Put(SurveyUrl(id), Update(SurveyStatus.Active), token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(SurveyStatus.Active, (await response.Content.ReadFromJsonAsync<SurveyResponse>())!.Status);
    }

    [Fact]
    public async Task Active_survey_returns_409()
    {
        var token = await MemberTokenAsync();
        var id = await CreateAsync(token, SurveyStatus.Active);

        var response = await _client.SendAsync(ApiClient.Put(SurveyUrl(id), Update(), token));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Survey.NotEditable", (await response.Content.ReadFromJsonAsync<ProblemResponse>())!.Code);
    }

    [Fact]
    public async Task Other_organizer_gets_403_for_update_get_and_duplicate()
    {
        var id = await CreateAsync(await MemberTokenAsync());
        var other = await MemberTokenAsync();

        var update = await _client.SendAsync(ApiClient.Put(SurveyUrl(id), Update(), other));
        var get = await _client.SendAsync(ApiClient.Get(SurveyUrl(id), other));
        var duplicate = await _client.SendAsync(SurveyRequests.Post<object?>($"{SurveyUrl(id)}/duplicate", null, other));

        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, get.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, duplicate.StatusCode);
    }

    [Fact]
    public async Task Unknown_survey_returns_404()
    {
        var response = await _client.SendAsync(ApiClient.Put(SurveyUrl(Guid.NewGuid()), Update(), await MemberTokenAsync()));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Student_gets_403()
    {
        var (_, tokens) = await _client.RegisterAndLoginAsync();

        var response = await _client.SendAsync(ApiClient.Put(SurveyUrl(Guid.NewGuid()), Update(), tokens.AccessToken));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_update_returns_400_per_question()
    {
        var token = await MemberTokenAsync();
        var id = await CreateAsync(token);

        var response = await _client.SendAsync(ApiClient.Put(SurveyUrl(id),
            Update(SurveyStatus.Draft, Choice(), new("Ocjena", QuestionType.Rating, true, null, 4)), token));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("questions[1].ScaleMax", (await response.Content.ReadFromJsonAsync<ProblemResponse>())!.Errors!.Keys);
    }

    [Fact]
    public async Task Duplicate_creates_new_draft_with_same_questions()
    {
        var token = await MemberTokenAsync();
        var id = await CreateAsync(token, SurveyStatus.Active);

        var response = await _client.SendAsync(SurveyRequests.Post<object?>($"{SurveyUrl(id)}/duplicate", null, token));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var copy = (await response.Content.ReadFromJsonAsync<SurveyResponse>())!;
        Assert.NotEqual(id, copy.Id);
        Assert.Equal("Izbori (kopija)", copy.Title);
        Assert.Equal(SurveyStatus.Draft, copy.Status);
        Assert.Equal(["Koga podržavate?", "Komentar"], copy.Questions.Select(q => q.Text));
        Assert.Equal(["Kandidat A", "Kandidat B"], copy.Questions[0].Options);
    }

    [Fact]
    public async Task Get_returns_own_survey_with_questions()
    {
        var token = await MemberTokenAsync();
        var id = await CreateAsync(token);

        var response = await _client.SendAsync(ApiClient.Get(SurveyUrl(id), token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<SurveyResponse>())!;
        Assert.Equal("Izbori", body.Title);
        Assert.Equal(2, body.Questions.Count);
    }

    [Fact]
    public async Task Mine_lists_only_own_surveys()
    {
        var token = await MemberTokenAsync();
        await CreateAsync(token, title: "Prva");
        await CreateAsync(token, SurveyStatus.Active, "Druga");
        await CreateAsync(await MemberTokenAsync(), title: "Tuđa");

        var response = await _client.SendAsync(ApiClient.Get($"{SurveyRequests.Url}/mine", token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<GetMySurveysResponse>())!;
        Assert.Equal(["Druga", "Prva"], body.Surveys.Select(s => s.Title).Order(StringComparer.Ordinal));
        Assert.All(body.Surveys, s => Assert.Equal(2, s.QuestionCount));
    }
}
