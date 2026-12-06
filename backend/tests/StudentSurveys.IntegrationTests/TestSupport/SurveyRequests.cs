using System.Net.Http.Headers;
using System.Net.Http.Json;
using StudentSuerverys.Application.Auth.Commands.Login;
using StudentSurveys.Core.Enums;

namespace StudentSurveys.IntegrationTests.TestSupport;

public static class SurveyRequests
{
    public const string Url = "/api/surveys";

    public static HttpRequestMessage Post<TBody>(string url, TBody body, string? accessToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }
        return request;
    }

    public static async Task<(TestUser User, LoginResponse Tokens)> RegisterMemberAndLoginAsync(this HttpClient client, ApiFactory factory)
    {
        var member = await client.RegisterAsync();
        await factory.ChangeRoleAsync(member.Email, UserRole.StudentAssociationMember);
        return (member, await client.LoginAsync(member));
    }
}
