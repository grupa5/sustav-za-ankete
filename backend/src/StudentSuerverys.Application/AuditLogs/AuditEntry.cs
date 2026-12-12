using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.AuditLogs;

/// <summary>What happened, who did it and to whom. <see cref="Description"/> is shown to administrators as is.</summary>
public sealed record AuditEntry(
    AuditAction Action,
    Guid? ActorId,
    string ActorName,
    string? ActorEmail,
    string Description,
    Guid? TargetId = null,
    string? TargetName = null);
