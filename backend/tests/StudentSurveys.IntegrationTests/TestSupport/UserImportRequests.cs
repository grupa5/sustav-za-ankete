using StudentSuerverys.Application.Users.Commands.ImportUsers;

namespace StudentSurveys.IntegrationTests.TestSupport;

public static class UserImportRequests
{
    public const string Url = "/api/users/import";

    public const string Header = "email;ime;prezime;jmbag;uloga";

    public static HttpRequestMessage Import(string content, string? accessToken) =>
        SurveyRequests.Post(Url, new ImportUsersCommand(content), accessToken);

    public static string NewJmbag() => string.Concat(Random.Shared.GetItems("0123456789".ToCharArray(), 10));

    public static string NewEmail() => $"uvoz.{Guid.NewGuid().ToString("N")[..10]}@algebra.hr";
}
