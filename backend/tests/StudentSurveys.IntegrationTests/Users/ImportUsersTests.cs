using System.Net;
using System.Net.Http.Json;
using StudentSuerverys.Application.Auth.Commands.Login;
using StudentSuerverys.Application.Users.Commands.ImportUsers;
using StudentSuerverys.Application.Users.Queries.GetCurrentUser;
using StudentSurveys.Api.Authorization;
using StudentSurveys.IntegrationTests.TestSupport;

namespace StudentSurveys.IntegrationTests.Users;

[Collection(ApiCollection.Name)]
public class ImportUsersTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private static string Csv(params string[] lines) =>
        string.Join("\r\n", lines.Prepend(UserImportRequests.Header));

    [Fact]
    public async Task Admin_imports_users_and_they_can_sign_in()
    {
        var (_, adminTokens) = await _client.RegisterAdminAndLoginAsync(factory);
        var email = UserImportRequests.NewEmail();

        var response = await _client.SendAsync(UserImportRequests.Import(
            Csv($"{email};Ana;Anić;{UserImportRequests.NewJmbag()};Student", "ne-email;Ivo;Ivić;;Student"),
            adminTokens.AccessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var report = (await response.Content.ReadFromJsonAsync<ImportUsersResponse>())!;
        Assert.Equal(1, report.ImportedCount);
        Assert.Equal(1, report.RejectedCount);
        Assert.Equal(3, Assert.Single(report.Rejected).Line);

        var login = await _client.PostAsJsonAsync(
            "/api/auth/login", new LoginCommand(email, Assert.Single(report.Imported).TemporaryPassword));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Imported_role_is_applied()
    {
        var (_, adminTokens) = await _client.RegisterAdminAndLoginAsync(factory);

        var response = await _client.SendAsync(UserImportRequests.Import(
            Csv($"{UserImportRequests.NewEmail()};Ivo;Ivić;{UserImportRequests.NewJmbag()};Organizator"),
            adminTokens.AccessToken));

        var report = (await response.Content.ReadFromJsonAsync<ImportUsersResponse>())!;
        Assert.Equal("StudentAssociationMember", Assert.Single(report.Imported).Role);
    }

    [Fact]
    public async Task Missing_columns_return_400()
    {
        var (_, adminTokens) = await _client.RegisterAdminAndLoginAsync(factory);

        var response = await _client.SendAsync(UserImportRequests.Import("email;ime\nana@algebra.hr;Ana", adminTokens.AccessToken));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("UserImport.MissingColumns", (await response.Content.ReadFromJsonAsync<ProblemResponse>())!.Code);
    }

    [Fact]
    public async Task Empty_file_returns_400()
    {
        var (_, adminTokens) = await _client.RegisterAdminAndLoginAsync(factory);

        var response = await _client.SendAsync(UserImportRequests.Import("", adminTokens.AccessToken));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Student_cannot_import()
    {
        var (_, tokens) = await _client.RegisterAndLoginAsync();

        var response = await _client.SendAsync(UserImportRequests.Import(Csv(), tokens.AccessToken));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Without_token_returns_401()
    {
        var response = await _client.SendAsync(UserImportRequests.Import(Csv(), null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Admin_gets_the_import_permission()
    {
        var (_, adminTokens) = await _client.RegisterAdminAndLoginAsync(factory);

        var me = await _client.SendAsync(ApiClient.Get("/api/users/me", adminTokens.AccessToken));

        var body = (await me.Content.ReadFromJsonAsync<GetCurrentUserResponse>())!;
        Assert.Contains(Policies.ImportUsers, body.Permissions);
    }
}
