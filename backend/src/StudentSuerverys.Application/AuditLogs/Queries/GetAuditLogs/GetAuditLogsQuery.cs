using Mediator;
using StudentSuerverys.Application.Common.Results;
using StudentSurveys.Core.Constants;

namespace StudentSuerverys.Application.AuditLogs.Queries.GetAuditLogs;

/// <param name="UserId">Entries where this user acted or was acted upon.</param>
/// <param name="Action">An <see cref="StudentSurveys.Core.Enums.AuditAction"/> name.</param>
/// <param name="From">Inclusive start of the period.</param>
/// <param name="To">Exclusive end of the period.</param>
public sealed record GetAuditLogsQuery(
    Guid? UserId = null,
    string? Action = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    int Page = 1,
    int PageSize = AuditLogRules.DefaultPageSize) : IQuery<Result<GetAuditLogsResponse>>;
