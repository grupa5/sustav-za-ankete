using StudentSuerverys.Application.AuditLogs;
using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.AuditLogs;

public class AuditEntriesTests
{
    [Theory]
    [InlineData(1, "1 pitanje")]
    [InlineData(2, "2 pitanja")]
    [InlineData(5, "5 pitanja")]
    [InlineData(11, "11 pitanja")]
    public void Survey_description_uses_croatian_plural(int questions, string expected)
    {
        var survey = Survey.Create(Guid.NewGuid(), "Anketa", null, SurveyStatus.Active, TestSurveys.QuestionEntities(questions));

        var entry = AuditEntries.SurveyCreated(TestUsers.Admin(), survey);

        Assert.Contains($"(aktivna, {expected})", entry.Description);
    }

    [Fact]
    public void Password_change_mentions_ended_sessions()
    {
        var entry = AuditEntries.PasswordChanged(TestUsers.Student(), 2);

        Assert.Equal("Promijenjena lozinka. Završene su ostale aktivne prijave (2).", entry.Description);
    }

    [Fact]
    public void Name_falls_back_to_email_when_empty()
    {
        Assert.Equal("ana@algebra.hr", AuditEntries.FullName(" ", " ", "ana@algebra.hr"));
    }

    [Theory]
    [InlineData(UserRole.Student, "Student")]
    [InlineData(UserRole.StudentAssociationMember, "Član studentske udruge")]
    [InlineData(UserRole.Admin, "Administrator")]
    public void Roles_use_the_labels_shown_in_the_app(UserRole role, string label)
    {
        Assert.Equal(label, AuditEntries.RoleLabel(role));
    }
}
