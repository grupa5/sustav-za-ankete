using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.AuditLogs;


public sealed record AuditEntry(
    AuditAction Action,
    Guid? ActorId,
    string ActorName,
    string? ActorEmail,
    string Description,
    Guid? TargetId = null,
    string? TargetName = null);
