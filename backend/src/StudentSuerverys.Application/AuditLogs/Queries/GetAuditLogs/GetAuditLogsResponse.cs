using StudentSurveys.Core.Entities;

namespace StudentSuerverys.Application.AuditLogs.Queries.GetAuditLogs;

public sealed record GetAuditLogsResponse(
    IReadOnlyList<AuditLogResponse> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record AuditLogResponse(
    Guid Id,
    DateTime OccurredAt,
    string Action,
    Guid? ActorId,
    string ActorName,
    string? ActorEmail,
    Guid? TargetId,
    string? TargetName,
    string Description)
{
    public static AuditLogResponse FromEntity(AuditLog log) => new(
        log.Id,
        log.OccurredAt,
        log.Action.ToString(),
        log.ActorId,
        log.ActorName,
        log.ActorEmail,
        log.TargetId,
        log.TargetName,
        log.Description);
}
