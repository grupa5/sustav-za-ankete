using System.Net;
using System.Net.Http.Json;
using StudentSuerverys.Application.Users.Queries.GetCurrentUser;
using StudentSuerverys.Application.Users.Queries.GetUsers;
using StudentSurveys.Api.Authorization;
using StudentSurveys.Core.Enums;
using StudentSurveys.IntegrationTests.TestSupport;

namespace StudentSurveys.IntegrationTests.Users;

[Collection(ApiCollection.Name)]
public class UsersEndpointsTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Me_without_token_returns_401()
    {
        var response = await _client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_with_invalid_token_returns_401()
    {
        var response = await _client.SendAsync(ApiClient.Get("/api/users/me", "not-a-jwt"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_returns_profile_and_permissions_of_student()
    {
        var (user, tokens) = await _client.RegisterAndLoginAsync();

        var response = await _client.SendAsync(ApiClient.Get("/api/users/me", tokens.AccessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<GetCurrentUserResponse>();
        Assert.Equal(user.Email, body!.User.Email);
        Assert.Equal(Roles.ForRole(UserRole.Student), body.Permissions);
    }

    [Fact]
    public async Task Student_cannot_list_users()
    {
        var (_, tokens) = await _client.RegisterAndLoginAsync();

        var response = await _client.SendAsync(ApiClient.Get("/api/users", tokens.AccessToken));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_can_list_users()
    {
        var user = await _client.RegisterAsync();
        await factory.ChangeRoleAsync(user.Email, UserRole.Admin);
        var tokens = await _client.LoginAsync(user);

        var response = await _client.SendAsync(ApiClient.Get("/api/users", tokens.AccessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<GetUsersResponse>();
        Assert.Contains(body!.Users, u => u.Email == user.Email);
    }
}
