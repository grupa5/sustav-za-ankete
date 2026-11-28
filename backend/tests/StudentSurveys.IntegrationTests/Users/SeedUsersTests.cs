using System.Net;
using System.Net.Http.Json;
using StudentSuerverys.Application.Users.Queries.GetCurrentUser;
using StudentSurveys.IntegrationTests.TestSupport;

namespace StudentSurveys.IntegrationTests.Users;

[Collection(ApiCollection.Name)]
public class SeedUsersTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData("admin@algebra.hr", ApiFactory.SeedAdminPassword, "Admin")]
    [InlineData("clan.udruge@algebra.hr", ApiFactory.SeedMemberPassword, "StudentAssociationMember")]
    [InlineData("student@algebra.hr", ApiFactory.SeedStudentPassword, "Student")]
    public async Task Seeded_user_can_log_in_with_expected_role(string email, string password, string role)
    {
        var tokens = await _client.LoginAsync(new TestUser(email, "", password, ""));

        var me = await _client.SendAsync(ApiClient.Get("/api/users/me", tokens.AccessToken));

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal(role, (await me.Content.ReadFromJsonAsync<GetCurrentUserResponse>())!.User.Role);
    }

    [Fact]
    public async Task Seeded_admin_can_list_users()
    {
        var tokens = await _client.LoginAsync(new TestUser("admin@algebra.hr", "", ApiFactory.SeedAdminPassword, ""));

        var response = await _client.SendAsync(ApiClient.Get("/api/users", tokens.AccessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
