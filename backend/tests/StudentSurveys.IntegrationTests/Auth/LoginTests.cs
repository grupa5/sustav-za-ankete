using System.Net;
using System.Net.Http.Json;
using StudentSuerverys.Application.Auth.Commands.Login;
using StudentSurveys.Core.Constants;
using StudentSurveys.IntegrationTests.TestSupport;

namespace StudentSurveys.IntegrationTests.Auth;

[Collection(ApiCollection.Name)]
public class LoginTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private Task<HttpResponseMessage> Login(string email, string password) =>
        _client.PostAsJsonAsync("/api/auth/login", new LoginCommand(email, password));

    [Fact]
    public async Task Valid_credentials_return_access_and_refresh_token()
    {
        var user = await _client.RegisterAsync();

        var response = await Login(user.Email, user.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var tokens = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.False(string.IsNullOrWhiteSpace(tokens!.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(tokens.RefreshToken));
        Assert.Equal("Bearer", tokens.TokenType);
        Assert.True(tokens.RefreshTokenExpiresAt > tokens.AccessTokenExpiresAt);
    }

    [Fact]
    public async Task Wrong_password_returns_401()
    {
        var user = await _client.RegisterAsync();

        var response = await Login(user.Email, "wrong-password");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Auth.InvalidCredentials", (await response.Content.ReadFromJsonAsync<ProblemResponse>())!.Code);
    }

    [Fact]
    public async Task Unknown_email_returns_same_error_as_wrong_password()
    {
        var response = await Login("nobody@algebra.hr", "whatever");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Auth.InvalidCredentials", (await response.Content.ReadFromJsonAsync<ProblemResponse>())!.Code);
    }

    [Fact]
    public async Task Account_is_locked_after_five_failed_attempts()
    {
        var user = await _client.RegisterAsync();

        for (var i = 0; i < UserRules.MaxFailedLoginAttempts - 1; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await Login(user.Email, "wrong")).StatusCode);
        }

        var fifth = await Login(user.Email, "wrong");
        Assert.Equal(HttpStatusCode.Forbidden, fifth.StatusCode);
        Assert.Equal("Auth.AccountLocked", (await fifth.Content.ReadFromJsonAsync<ProblemResponse>())!.Code);

        var correctPassword = await Login(user.Email, user.Password);
        Assert.Equal(HttpStatusCode.Forbidden, correctPassword.StatusCode);
    }

    [Fact]
    public async Task Deactivated_user_cannot_log_in()
    {
        var user = await _client.RegisterAsync();
        await factory.UpdateUserAsync(user.Email, u => u.Deactivate());

        var response = await Login(user.Email, user.Password);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("Auth.AccountDeactivated", (await response.Content.ReadFromJsonAsync<ProblemResponse>())!.Code);
    }
}
