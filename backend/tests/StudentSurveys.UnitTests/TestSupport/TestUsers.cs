using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;

namespace StudentSurveys.UnitTests.TestSupport;

public static class TestUsers
{
    public const string Password = "secret1";

    public static User Student(
        string email = "ana.anic@algebra.hr",
        string username = "ana.anic",
        string jmbag = "0036512345",
        string passwordHash = FakePasswordService.Prefix + Password) =>
        User.CreateStudent(email, username, "Ana", "Anić", jmbag, passwordHash);

    public static User Admin(string email = "admin@algebra.hr", string username = "admin") =>
        User.Create(email, username, "Ad", "Min", null, FakePasswordService.Prefix + Password, UserRole.Admin);
}
