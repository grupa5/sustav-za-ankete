using System.Net;
using System.Net.Http.Json;
using StudentSuerverys.Application.Auth.Commands.Logout;
using StudentSuerverys.Application.Auth.Commands.RefreshTokens;
using StudentSurveys.IntegrationTests.TestSupport;

namespace StudentSurveys.IntegrationTests.Auth;

[Collection(ApiCollection.Name)]
public class RefreshAndLogoutTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private Task<HttpResponseMessage> Refresh(string refreshToken) =>
        _client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokensCommand(refreshToken));

    private Task<HttpResponseMessage> Logout(string refreshToken) =>
        _client.PostAsJsonAsync("/api/auth/logout", new LogoutCommand(refreshToken));

    private Task<HttpResponseMessage> Me(string accessToken) =>
        _client.SendAsync(ApiClient.Get("/api/users/me", accessToken));

    [Fact]
    public async Task Refresh_returns_new_token_pair_and_old_refresh_token_stops_working()
    {
        var (_, tokens) = await _client.RegisterAndLoginAsync();

        var response = await Refresh(tokens.RefreshToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var newTokens = await response.Content.ReadFromJsonAsync<RefreshTokensResponse>();
        Assert.NotEqual(tokens.RefreshToken, newTokens!.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, (await Me(newTokens.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Reusing_old_refresh_token_revokes_whole_session()
    {
        var (_, tokens) = await _client.RegisterAndLoginAsync();
        var newTokens = (await (await Refresh(tokens.RefreshToken)).Content.ReadFromJsonAsync<RefreshTokensResponse>())!;

        var reuse = await Refresh(tokens.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Refresh(newTokens.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Me(newTokens.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task After_logout_access_token_is_rejected()
    {
        var (_, tokens) = await _client.RegisterAndLoginAsync();
        Assert.Equal(HttpStatusCode.OK, (await Me(tokens.AccessToken)).StatusCode);

        var logout = await Logout(tokens.RefreshToken);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Me(tokens.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task After_logout_refresh_token_is_rejected()
    {
        var (_, tokens) = await _client.RegisterAndLoginAsync();

        await Logout(tokens.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, (await Refresh(tokens.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task Logging_out_twice_does_not_fail()
    {
        var (_, tokens) = await _client.RegisterAndLoginAsync();

        await Logout(tokens.RefreshToken);
        var second = await Logout(tokens.RefreshToken);

        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
    }

    [Fact]
    public async Task Logout_ends_only_its_own_session()
    {
        var (user, first) = await _client.RegisterAndLoginAsync();
        var second = await _client.LoginAsync(user);

        await Logout(first.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, (await Me(first.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Me(second.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Deactivating_user_invalidates_existing_access_token()
    {
        var (user, tokens) = await _client.RegisterAndLoginAsync();

        await factory.UpdateUserAsync(user.Email, u => u.Deactivate());

        Assert.Equal(HttpStatusCode.Unauthorized, (await Me(tokens.AccessToken)).StatusCode);
    }
}
