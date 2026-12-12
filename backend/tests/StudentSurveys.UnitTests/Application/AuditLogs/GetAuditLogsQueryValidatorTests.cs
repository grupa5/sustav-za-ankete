using StudentSuerverys.Application.AuditLogs.Queries.GetAuditLogs;

namespace StudentSurveys.UnitTests.Application.AuditLogs;

public class GetAuditLogsQueryValidatorTests
{
    private readonly GetAuditLogsQueryValidator _validator = new();

    [Fact]
    public void Empty_query_is_valid()
    {
        Assert.True(_validator.Validate(new GetAuditLogsQuery()).IsValid);
    }

    [Theory]
    [InlineData("loginSucceeded")]
    [InlineData("Unknown")]
    [InlineData("2")]
    public void Unknown_action_fails(string action)
    {
        var result = _validator.Validate(new GetAuditLogsQuery(Action: action));

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(GetAuditLogsQuery.Action));
    }

    [Fact]
    public void End_before_start_fails()
    {
        var now = DateTimeOffset.UtcNow;

        var result = _validator.Validate(new GetAuditLogsQuery(From: now, To: now.AddDays(-1)));

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(GetAuditLogsQuery.To));
    }

    [Theory]
    [InlineData(0, 25)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void Invalid_paging_fails(int page, int pageSize)
    {
        Assert.False(_validator.Validate(new GetAuditLogsQuery(Page: page, PageSize: pageSize)).IsValid);
    }
}
