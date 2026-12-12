using StudentSuerverys.Application.AuditLogs;
using StudentSuerverys.Application.Common.Interfaces;

namespace StudentSurveys.UnitTests.TestSupport;

public sealed class FakeAuditLogger : IAuditLogger
{
    public List<AuditEntry> Entries { get; } = [];

    public ValueTask LogAsync(AuditEntry entry)
    {
        Entries.Add(entry);
        return ValueTask.CompletedTask;
    }
}
