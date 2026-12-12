using StudentSuerverys.Application.AuditLogs;

namespace StudentSuerverys.Application.Common.Interfaces;

/// <summary>
/// Records an entry in the audit trail. The entry is stamped with the current time and queued; it is written to
/// the database in the background so that auditing does not slow down the request (SCRUM-628).
/// </summary>
public interface IAuditLogger
{
    /// <remarks>
    /// Takes no cancellation token on purpose: it is called after the action has been saved, and the entry must be
    /// recorded even if the client has already disconnected.
    /// </remarks>
    ValueTask LogAsync(AuditEntry entry);
}
