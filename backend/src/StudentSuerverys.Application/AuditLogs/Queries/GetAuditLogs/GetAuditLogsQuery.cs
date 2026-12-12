using Mediator;
using StudentSuerverys.Application.Common.Results;
using StudentSurveys.Core.Constants;

namespace StudentSuerverys.Application.AuditLogs.Queries.GetAuditLogs;

public sealed record GetAuditLogsQuery(
    Guid? UserId = null,
    string? Action = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    int Page = 1,
    int PageSize = AuditLogRules.DefaultPageSize) : IQuery<Result<GetAuditLogsResponse>>;
