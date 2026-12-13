using StudentSuerverys.Application.Users.Import;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.Users;

public class UserImportReportBuilderTests
{
    [Fact]
    public void Builds_a_summary_sorted_by_line()
    {
        var report = new UserImportReportBuilder()
            .AddRejected(new RejectedUserRow(5, "x@algebra.hr", "Neispravan email."))
            .AddImported(new ImportedUser(4, TestUsers.Student(), "Privremena1"))
            .AddRejected(new RejectedUserRow(3, "y@algebra.hr", "Nedostaje ime."))
            .Build();

        Assert.Equal(1, report.ImportedCount);
        Assert.Equal(2, report.RejectedCount);
        Assert.Equal([3, 5], report.Rejected.Select(r => r.Line));
        Assert.Equal("Privremena1", Assert.Single(report.Imported).TemporaryPassword);
    }

    [Fact]
    public void Empty_builder_gives_an_empty_summary()
    {
        var report = new UserImportReportBuilder().Build();

        Assert.Equal(0, report.ImportedCount);
        Assert.Empty(report.Imported);
        Assert.Empty(report.Rejected);
    }

    [Fact]
    public async Task Collects_rows_it_is_notified_about()
    {
        var report = new UserImportReportBuilder();
        var notifier = new UserImportNotifier();
        notifier.Subscribe(report);

        await notifier.RowRejectedAsync(new RejectedUserRow(2, "x@algebra.hr", "Neispravan email."));
        await notifier.UserImportedAsync(new ImportedUser(3, TestUsers.Student(), "Privremena1"));

        var summary = report.Build();
        Assert.Equal(1, summary.ImportedCount);
        Assert.Equal(1, summary.RejectedCount);
    }
}
