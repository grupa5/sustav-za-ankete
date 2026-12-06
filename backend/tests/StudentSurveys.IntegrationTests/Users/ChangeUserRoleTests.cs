using System.Net;
using System.Net.Http.Json;
using StudentSuerverys.Application.Auth.Commands.RefreshTokens;
using StudentSuerverys.Application.Users.Commands.ChangeUserRole;
using StudentSuerverys.Application.Users.Common;
using StudentSuerverys.Application.Users.Queries.GetCurrentUser;
using StudentSurveys.Api.Authorization;
using StudentSurveys.Core.Enums;
using StudentSurveys.IntegrationTests.TestSupport;

namespace StudentSurveys.IntegrationTests.Users;

[Collection(ApiCollection.Name)]
public class ChangeUserRoleTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private static string RoleUrl(Guid id) => $"/api/users/{id}/role";

    [Fact]
    public async Task Admin_changes_student_to_association_member()
    {
        var (_, adminTokens) = await _client.RegisterAdminAndLoginAsync(factory);
        var student = await _client.RegisterAsync();
        var studentId = await factory.GetUserIdAsync(student.Email);

        var response = await _client.SendAsync(ApiClient.Put(
            RoleUrl(studentId), new ChangeUserRoleRequest("StudentAssociationMember"), adminTokens.AccessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("StudentAssociationMember", (await response.Content.ReadFromJsonAsync<UserResponse>())!.Role);
    }

    [Fact]
    public async Task New_role_applies_after_token_refresh()
    {
        var (_, adminTokens) = await _client.RegisterAdminAndLoginAsync(factory);
        var (student, studentTokens) = await _client.RegisterAndLoginAsync();
        var studentId = await factory.GetUserIdAsync(student.Email);

        await _client.SendAsync(ApiClient.Put(
            RoleUrl(studentId), new ChangeUserRoleRequest("StudentAssociationMember"), adminTokens.AccessToken));

        var refresh = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokensCommand(studentTokens.RefreshToken));
        var refreshed = (await refresh.Content.ReadFromJsonAsync<RefreshTokensResponse>())!;
        var me = await _client.SendAsync(ApiClient.Get("/api/users/me", refreshed.AccessToken));

        var body = (await me.Content.ReadFromJsonAsync<GetCurrentUserResponse>())!;
        Assert.Equal("StudentAssociationMember", body.User.Role);
        Assert.Equal(Roles.ForRole(UserRole.StudentAssociationMember), body.Permissions);
    }

    [Fact]
    public async Task Student_cannot_change_roles()
    {
        var (student, tokens) = await _client.RegisterAndLoginAsync();
        var studentId = await factory.GetUserIdAsync(student.Email);

        var response = await _client.SendAsync(ApiClient.Put(
            RoleUrl(studentId), new ChangeUserRoleRequest("Admin"), tokens.AccessToken));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Without_token_returns_401()
    {
        var response = await _client.SendAsync(ApiClient.Put(
            RoleUrl(Guid.NewGuid()), new ChangeUserRoleRequest("Admin"), null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Admin_cannot_change_own_role()
    {
        var (admin, tokens) = await _client.RegisterAdminAndLoginAsync(factory);
        var adminId = await factory.GetUserIdAsync(admin.Email);

        var response = await _client.SendAsync(ApiClient.Put(
            RoleUrl(adminId), new ChangeUserRoleRequest("Student"), tokens.AccessToken));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("User.CannotChangeOwnRole", (await response.Content.ReadFromJsonAsync<ProblemResponse>())!.Code);
    }

    [Fact]
    public async Task Unknown_user_returns_404()
    {
        var (_, tokens) = await _client.RegisterAdminAndLoginAsync(factory);

        var response = await _client.SendAsync(ApiClient.Put(
            RoleUrl(Guid.NewGuid()), new ChangeUserRoleRequest("Student"), tokens.AccessToken));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Organizer")]
    [InlineData("admin")]
    [InlineData("3")]
    public async Task Unknown_role_returns_400(string role)
    {
        var (_, tokens) = await _client.RegisterAdminAndLoginAsync(factory);
        var student = await _client.RegisterAsync();
        var studentId = await factory.GetUserIdAsync(student.Email);

        var response = await _client.SendAsync(ApiClient.Put(
            RoleUrl(studentId), new ChangeUserRoleRequest(role), tokens.AccessToken));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
