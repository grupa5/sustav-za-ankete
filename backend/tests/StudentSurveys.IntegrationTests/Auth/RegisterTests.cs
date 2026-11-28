using System.Net;
using System.Net.Http.Json;
using StudentSuerverys.Application.Auth.Commands.Register;
using StudentSurveys.IntegrationTests.TestSupport;

namespace StudentSurveys.IntegrationTests.Auth;

[Collection(ApiCollection.Name)]
public class RegisterTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Register_creates_student()
    {
        var user = ApiClient.NewUser();

        var response = await _client.PostAsJsonAsync("/api/auth/register", ApiClient.RegisterCommand(user));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<RegisterResponse>();
        Assert.Equal(user.Email, body!.Email);
        Assert.Equal("Student", body.Role);
    }

    [Fact]
    public async Task Duplicate_email_in_different_case_returns_conflict()
    {
        var user = await _client.RegisterAsync();
        var duplicate = ApiClient.NewUser() with { Email = user.Email.ToUpperInvariant() };

        var response = await _client.PostAsJsonAsync("/api/auth/register", ApiClient.RegisterCommand(duplicate));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Auth.EmailTaken", (await response.Content.ReadFromJsonAsync<ProblemResponse>())!.Code);
    }

    [Fact]
    public async Task Duplicate_username_returns_conflict()
    {
        var user = await _client.RegisterAsync();
        var duplicate = ApiClient.NewUser() with { Username = user.Username.ToUpperInvariant() };

        var response = await _client.PostAsJsonAsync("/api/auth/register", ApiClient.RegisterCommand(duplicate));

        Assert.Equal("Auth.UsernameTaken", (await response.Content.ReadFromJsonAsync<ProblemResponse>())!.Code);
    }

    [Fact]
    public async Task Duplicate_jmbag_returns_conflict()
    {
        var user = await _client.RegisterAsync();
        var duplicate = ApiClient.NewUser() with { Jmbag = user.Jmbag };

        var response = await _client.PostAsJsonAsync("/api/auth/register", ApiClient.RegisterCommand(duplicate));

        Assert.Equal("Auth.JmbagTaken", (await response.Content.ReadFromJsonAsync<ProblemResponse>())!.Code);
    }

    [Fact]
    public async Task Invalid_data_returns_validation_errors_per_field()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterCommand("not-an-email", "a", "1234", "", "User", "12"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
        Assert.Equal("Validation.Failed", problem!.Code);
        Assert.Contains("email", problem.Errors!.Keys);
        Assert.Contains("username", problem.Errors.Keys);
        Assert.Contains("password", problem.Errors.Keys);
        Assert.Contains("firstName", problem.Errors.Keys);
        Assert.Contains("jmbag", problem.Errors.Keys);
    }
}
