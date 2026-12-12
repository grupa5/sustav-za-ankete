using System.ComponentModel.DataAnnotations;

namespace StudentSurveys.Infrastructure.Auditing;

public sealed class AuditLogOptions
{
    public const string SectionName = "AuditLog";

    [Range(1, 1_000_000)]
    public int QueueCapacity { get; set; } = 10_000;

    [Range(1, 10_000)]
    public int BatchSize { get; set; } = 200;
}
