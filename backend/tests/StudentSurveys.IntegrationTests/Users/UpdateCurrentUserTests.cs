using System.Net;
using System.Net.Http.Json;
using StudentSuerverys.Application.Users.Commands.UpdateCurrentUser;
using StudentSuerverys.Application.Users.Common;
using StudentSuerverys.Application.Users.Queries.GetCurrentUser;
using StudentSurveys.IntegrationTests.TestSupport;

namespace StudentSurveys.IntegrationTests.Users;

[Collection(ApiCollection.Name)]
public class UpdateCurrentUserTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task User_updates_own_name_and_username()
    {
        var (user, tokens) = await _client.RegisterAndLoginAsync();
        var newUsername = $"{user.Username}.new";

        var response = await _client.SendAsync(ApiClient.Put(
            "/api/users/me", new UpdateCurrentUserCommand(" Marko ", "Marić", newUsername), tokens.AccessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<UserResponse>())!;
        Assert.Equal("Marko", body.FirstName);
        Assert.Equal(newUsername, body.Username);

        var me = await _client.SendAsync(ApiClient.Get("/api/users/me", tokens.AccessToken));
        var current = (await me.Content.ReadFromJsonAsync<GetCurrentUserResponse>())!.User;
        Assert.Equal("Marić", current.LastName);
        Assert.Equal(user.Email, current.Email);
        Assert.Equal(user.Jmbag, current.Jmbag);
    }

    [Fact]
    public async Task Keeping_own_username_is_allowed()
    {
        var (user, tokens) = await _client.RegisterAndLoginAsync();

        var response = await _client.SendAsync(ApiClient.Put(
            "/api/users/me", new UpdateCurrentUserCommand("Test", "Korisnik", user.Username), tokens.AccessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Username_of_another_user_returns_conflict()
    {
        var other = await _client.RegisterAsync();
        var (_, tokens) = await _client.RegisterAndLoginAsync();

        var response = await _client.SendAsync(ApiClient.Put(
            "/api/users/me", new UpdateCurrentUserCommand("Test", "User", other.Username), tokens.AccessToken));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Auth.UsernameTaken", (await response.Content.ReadFromJsonAsync<ProblemResponse>())!.Code);
    }

    [Fact]
    public async Task Invalid_data_returns_400_with_field_errors()
    {
        var (_, tokens) = await _client.RegisterAndLoginAsync();

        var response = await _client.SendAsync(ApiClient.Put(
            "/api/users/me", new UpdateCurrentUserCommand("", "User", "a b"), tokens.AccessToken));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = (await response.Content.ReadFromJsonAsync<ProblemResponse>())!;
        Assert.Contains(problem.Errors!.Keys, k => k.Equals("firstName", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(problem.Errors!.Keys, k => k.Equals("username", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Without_token_returns_401()
    {
        var response = await _client.SendAsync(ApiClient.Put(
            "/api/users/me", new UpdateCurrentUserCommand("Test", "User", "test.user"), null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
