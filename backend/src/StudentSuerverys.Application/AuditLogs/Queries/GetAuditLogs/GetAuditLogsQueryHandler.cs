using Mediator;
using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.AuditLogs.Queries.GetAuditLogs;

public sealed class GetAuditLogsQueryHandler(IDbContext dbContext)
    : IQueryHandler<GetAuditLogsQuery, Result<GetAuditLogsResponse>>
{
    public async ValueTask<Result<GetAuditLogsResponse>> Handle(GetAuditLogsQuery query, CancellationToken cancellationToken)
    {
        var logs = dbContext.AuditLogs.AsNoTracking();

        if (query.UserId is { } userId)
            logs = logs.Where(l => l.ActorId == userId || l.TargetId == userId);

        if (query.Action is not null)
        {
            var action = Enum.Parse<AuditAction>(query.Action);
            logs = logs.Where(l => l.Action == action);
        }

        if (query.From is { } from)
        {
            var fromUtc = from.UtcDateTime;
            logs = logs.Where(l => l.OccurredAt >= fromUtc);
        }

        if (query.To is { } to)
        {
            var toUtc = to.UtcDateTime;
            logs = logs.Where(l => l.OccurredAt < toUtc);
        }

        var totalCount = await logs.CountAsync(cancellationToken);

        var page = await logs
            .OrderByDescending(l => l.OccurredAt)
            .ThenByDescending(l => l.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return Result<GetAuditLogsResponse>.Success(new GetAuditLogsResponse(
            page.Select(AuditLogResponse.FromEntity).ToList(),
            totalCount,
            query.Page,
            query.PageSize));
    }
}
