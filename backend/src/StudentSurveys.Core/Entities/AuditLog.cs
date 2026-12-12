using StudentSurveys.Core.Common;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Enums;

namespace StudentSurveys.Core.Entities;

/// <summary>
/// One entry of the audit trail (who did what, when). Entries are append-only: once written they are never
/// changed or deleted, which is enforced by the DbContext and by a database trigger.
/// Names are copied at the time of the action so the entry stays accurate if the user later changes them.
/// </summary>
public class AuditLog
{
    private AuditLog()
    {
    }

    public Guid Id { get; private set; } = Guid.CreateVersion7();

    public DateTime OccurredAt { get; private set; }

    public AuditAction Action { get; private set; }

    public Guid? ActorId { get; private set; }

    public string ActorName { get; private set; } = string.Empty;

    public string? ActorEmail { get; private set; }

    public Guid? TargetId { get; private set; }

    public string? TargetName { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public static AuditLog Record(
        DateTime occurredAt,
        AuditAction action,
        Guid? actorId,
        string actorName,
        string? actorEmail,
        Guid? targetId,
        string? targetName,
        string description) =>
        new()
        {
            OccurredAt = occurredAt,
            Action = Guard.Defined(action, nameof(Action)),
            ActorId = actorId,
            ActorName = Truncate(Guard.NotEmpty(actorName, nameof(ActorName)), AuditLogRules.NameMaxLength),
            ActorEmail = TruncateOrNull(actorEmail, AuditLogRules.NameMaxLength),
            TargetId = targetId,
            TargetName = TruncateOrNull(targetName, AuditLogRules.NameMaxLength),
            Description = Truncate(Guard.NotEmpty(description, nameof(Description)), AuditLogRules.DescriptionMaxLength),
        };

    private static string? TruncateOrNull(string? value, int max) =>
        string.IsNullOrWhiteSpace(value) ? null : Truncate(value.Trim(), max);

    // Values come from user input (e.g. an e-mail typed at login), so they are shortened instead of rejected:
    // an audit entry must never be lost because of its length.
    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";
}
