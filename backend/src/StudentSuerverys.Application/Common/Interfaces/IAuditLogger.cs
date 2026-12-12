using StudentSuerverys.Application.AuditLogs;

namespace StudentSuerverys.Application.Common.Interfaces;

public interface IAuditLogger
{
    ValueTask LogAsync(AuditEntry entry);
}
