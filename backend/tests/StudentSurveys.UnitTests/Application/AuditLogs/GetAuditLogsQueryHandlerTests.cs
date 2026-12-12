using StudentSuerverys.Application.AuditLogs.Queries.GetAuditLogs;
using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.AuditLogs;

public class GetAuditLogsQueryHandlerTests : IDisposable
{
    private static readonly DateTime Day = new(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc);

    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Admin = Guid.NewGuid();

    private readonly HandlerTestContext _context = new();

    private GetAuditLogsQueryHandler Handler() => new(_context.Db);

    private static AuditLog Log(DateTime at, AuditAction action, Guid? actor, Guid? target = null) =>
        AuditLog.Record(at, action, actor, "Netko", null, target, target is null ? null : "Netko drugi", "Opis.");

    private Task SeedDefaultAsync() => _context.SeedAsync(
        Log(Day.AddHours(8), AuditAction.LoginSucceeded, Ana),
        Log(Day.AddHours(9), AuditAction.LoginSucceeded, Admin),
        Log(Day.AddHours(10), AuditAction.UserRoleChanged, Admin, Ana),
        Log(Day.AddDays(1).AddHours(8), AuditAction.LoggedOut, Ana));

    [Fact]
    public async Task Returns_newest_entries_first()
    {
        await SeedDefaultAsync();

        var result = await Handler().Handle(new GetAuditLogsQuery(), CancellationToken.None);

        Assert.Equal(4, result.Value.TotalCount);
        Assert.Equal(
            ["LoggedOut", "UserRoleChanged", "LoginSucceeded", "LoginSucceeded"],
            result.Value.Items.Select(i => i.Action));
    }

    [Fact]
    public async Task User_filter_matches_entries_by_and_about_the_user()
    {
        await SeedDefaultAsync();

        var result = await Handler().Handle(new GetAuditLogsQuery(UserId: Ana), CancellationToken.None);

        Assert.Equal(["LoggedOut", "UserRoleChanged", "LoginSucceeded"], result.Value.Items.Select(i => i.Action));
    }

    [Fact]
    public async Task Action_filter()
    {
        await SeedDefaultAsync();

        var result = await Handler().Handle(new GetAuditLogsQuery(Action: "LoginSucceeded"), CancellationToken.None);

        Assert.Equal(2, result.Value.TotalCount);
        Assert.All(result.Value.Items, i => Assert.Equal("LoginSucceeded", i.Action));
    }

    [Fact]
    public async Task Period_includes_start_and_excludes_end()
    {
        await SeedDefaultAsync();

        var result = await Handler().Handle(
            new GetAuditLogsQuery(From: Day.AddHours(9), To: Day.AddDays(1)), CancellationToken.None);

        Assert.Equal(["UserRoleChanged", "LoginSucceeded"], result.Value.Items.Select(i => i.Action));
    }

    [Fact]
    public async Task Period_given_with_a_time_zone_is_compared_in_utc()
    {
        await SeedDefaultAsync();

        // 10.12. 00:00–24:00 in Zagreb (UTC+1) is 09.12. 23:00 – 10.12. 23:00 UTC.
        var zagreb = TimeSpan.FromHours(1);
        var result = await Handler().Handle(
            new GetAuditLogsQuery(
                From: new DateTimeOffset(2026, 12, 10, 0, 0, 0, zagreb),
                To: new DateTimeOffset(2026, 12, 11, 0, 0, 0, zagreb)),
            CancellationToken.None);

        Assert.Equal(3, result.Value.TotalCount);
    }

    [Fact]
    public async Task Pages_through_results()
    {
        await SeedDefaultAsync();

        var result = await Handler().Handle(new GetAuditLogsQuery(Page: 2, PageSize: 3), CancellationToken.None);

        Assert.Equal(4, result.Value.TotalCount);
        Assert.Equal(2, result.Value.Page);
        Assert.Equal(3, result.Value.PageSize);
        Assert.Equal(Day.AddHours(8), Assert.Single(result.Value.Items).OccurredAt);
    }

    public void Dispose() => _context.Dispose();
}
