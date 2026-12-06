using StudentSuerverys.Application.Password.Commands.ChangePassword;

namespace StudentSurveys.IntegrationTests.TestSupport;

public static class PasswordRequests
{
    public const string Url = "/api/users/me/password";

    public static HttpRequestMessage Change(string currentPassword, string newPassword, string? accessToken) =>
        ApiClient.Put(Url, new ChangePasswordCommand(currentPassword, newPassword), accessToken);
}
