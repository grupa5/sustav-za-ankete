using System.ComponentModel.DataAnnotations;

namespace StudentSurveys.Infrastructure.Auditing;

public sealed class AuditLogOptions
{
    public const string SectionName = "AuditLog";

    /// <summary>How many entries may wait to be written. When full, callers wait (entries are never dropped).</summary>
    [Range(1, 1_000_000)]
    public int QueueCapacity { get; set; } = 10_000;

    /// <summary>The most entries written to the database in one round trip.</summary>
    [Range(1, 10_000)]
    public int BatchSize { get; set; } = 200;
}
