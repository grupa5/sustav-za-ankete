using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using StudentSuerverys.Application.Auth.Commands.Login;
using StudentSuerverys.Application.Auth.Commands.RefreshTokens;
using StudentSuerverys.Application.Password.Commands.ChangePassword;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Enums;
using StudentSurveys.IntegrationTests.TestSupport;

namespace StudentSurveys.IntegrationTests.Password;

[Collection(ApiCollection.Name)]
public class ChangePasswordTests(ApiFactory factory)
{
    private const string NewPassword = "novaLozinka1";

    private readonly HttpClient _client = factory.CreateClient();

    private Task<HttpResponseMessage> Login(string email, string password) =>
        _client.PostAsJsonAsync("/api/auth/login", new LoginCommand(email, password));

    private Task<HttpResponseMessage> Refresh(string refreshToken) =>
        _client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokensCommand(refreshToken));

    private Task<HttpResponseMessage> Me(string accessToken) =>
        _client.SendAsync(ApiClient.Get("/api/users/me", accessToken));

    private static async Task<string> ErrorCode(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemResponse>())!.Code;

    [Fact]
    public async Task Change_returns_200_and_only_the_new_password_works_afterwards()
    {
        var (user, tokens) = await _client.RegisterAndLoginAsync();

        var response = await _client.SendAsync(PasswordRequests.Change(user.Password, NewPassword, tokens.AccessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<ChangePasswordResponse>())!;
        Assert.NotEqual(default, body.ChangedAt);
        Assert.Equal(0, body.RevokedSessions);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(user.Email, user.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Login(user.Email, NewPassword)).StatusCode);
    }

    [Fact]
    public async Task User_stays_signed_in_after_the_change()
    {
        var (user, tokens) = await _client.RegisterAndLoginAsync();

        await _client.SendAsync(PasswordRequests.Change(user.Password, NewPassword, tokens.AccessToken));

        var me = await _client.SendAsync(ApiClient.Get("/api/users/me", tokens.AccessToken));
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task Wrong_current_password_returns_400_and_password_is_unchanged()
    {
        var (user, tokens) = await _client.RegisterAndLoginAsync();

        var response = await _client.SendAsync(PasswordRequests.Change("wrong-password", NewPassword, tokens.AccessToken));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Password.InvalidCurrentPassword", await ErrorCode(response));
        Assert.Equal(HttpStatusCode.OK, (await Login(user.Email, user.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(user.Email, NewPassword)).StatusCode);
    }

    [Fact]
    public async Task Wrong_current_password_does_not_lock_the_account()
    {
        var (user, tokens) = await _client.RegisterAndLoginAsync();

        for (var i = 0; i < UserRules.MaxFailedLoginAttempts + 1; i++)
        {
            var response = await _client.SendAsync(PasswordRequests.Change("wrong-password", NewPassword, tokens.AccessToken));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        Assert.Equal(HttpStatusCode.OK, (await Login(user.Email, user.Password)).StatusCode);
    }

    [Fact]
    public async Task Too_short_new_password_returns_400_and_password_is_unchanged()
    {
        var (user, tokens) = await _client.RegisterAndLoginAsync();
        var shortPassword = new string('a', UserRules.PasswordMinLength - 1);

        var response = await _client.SendAsync(PasswordRequests.Change(user.Password, shortPassword, tokens.AccessToken));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Password.TooShort", await ErrorCode(response));
        Assert.Equal(HttpStatusCode.OK, (await Login(user.Email, user.Password)).StatusCode);
    }

    [Fact]
    public async Task New_password_of_exactly_minimum_length_is_accepted()
    {
        var (user, tokens) = await _client.RegisterAndLoginAsync();
        var minimum = new string('b', UserRules.PasswordMinLength);

        var response = await _client.SendAsync(PasswordRequests.Change(user.Password, minimum, tokens.AccessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Login(user.Email, minimum)).StatusCode);
    }

    [Fact]
    public async Task New_password_equal_to_current_returns_400()
    {
        var (user, tokens) = await _client.RegisterAndLoginAsync();

        var response = await _client.SendAsync(PasswordRequests.Change(user.Password, user.Password, tokens.AccessToken));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Password.SameAsCurrent", await ErrorCode(response));
    }

    [Fact]
    public async Task Empty_fields_return_400_with_field_errors()
    {
        var (_, tokens) = await _client.RegisterAndLoginAsync();

        var response = await _client.SendAsync(PasswordRequests.Change("", "", tokens.AccessToken));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = (await response.Content.ReadFromJsonAsync<ProblemResponse>())!;
        Assert.Contains(problem.Errors!.Keys, k => k.Equals("currentPassword", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(problem.Errors!.Keys, k => k.Equals("newPassword", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Without_token_returns_401()
    {
        var response = await _client.SendAsync(PasswordRequests.Change(ApiClient.Password, NewPassword, null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(UserRole.Student)]
    [InlineData(UserRole.StudentAssociationMember)]
    [InlineData(UserRole.Admin)]
    public async Task Every_role_can_change_own_password(UserRole role)
    {
        var user = await _client.RegisterAsync();
        await factory.ChangeRoleAsync(user.Email, role);
        var tokens = await _client.LoginAsync(user);

        var me = await _client.SendAsync(ApiClient.Get("/api/users/me", tokens.AccessToken));
        using var body = JsonDocument.Parse(await me.Content.ReadAsStringAsync());
        var permissions = body.RootElement.GetProperty("permissions").EnumerateArray().Select(p => p.GetString());
        Assert.Contains("profile.change-password", permissions);

        var response = await _client.SendAsync(PasswordRequests.Change(user.Password, NewPassword, tokens.AccessToken));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Other_sessions_are_logged_out_and_current_session_stays_active()
    {
        var (user, current) = await _client.RegisterAndLoginAsync();
        var other = await _client.LoginAsync(user);

        var response = await _client.SendAsync(PasswordRequests.Change(user.Password, NewPassword, current.AccessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, (await response.Content.ReadFromJsonAsync<ChangePasswordResponse>())!.RevokedSessions);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Me(other.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Refresh(other.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Me(current.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Refresh(current.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task Response_never_contains_the_passwords()
    {
        var (user, tokens) = await _client.RegisterAndLoginAsync();

        var failed = await _client.SendAsync(PasswordRequests.Change(user.Password, user.Password, tokens.AccessToken));
        var body = await failed.Content.ReadAsStringAsync();

        Assert.DoesNotContain(user.Password, body);
    }
}
