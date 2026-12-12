using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StudentSurveys.Core.Entities;
using StudentSurveys.Infrastructure.Persistence;

namespace StudentSurveys.Infrastructure.Auditing;

/// <summary>
/// Saves queued audit entries in batches on a single background task, so a burst of requests turns into a few
/// INSERTs instead of one per request. Whatever is still queued when the application stops is written before exit.
/// </summary>
public sealed class AuditLogWriter(
    AuditLogQueue queue,
    IServiceScopeFactory scopeFactory,
    IOptions<AuditLogOptions> options,
    ILogger<AuditLogWriter> logger) : BackgroundService
{
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5)];

    private readonly int _batchSize = options.Value.BatchSize;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var batch = new List<AuditLog>(_batchSize);

        try
        {
            while (await queue.Reader.WaitToReadAsync(stoppingToken))
            {
                while (batch.Count < _batchSize && queue.Reader.TryRead(out var log))
                {
                    batch.Add(log);
                }

                await WriteAsync(batch);
                batch.Clear();
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Application is stopping; StopAsync writes what is left.
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);

        // Done here rather than at the end of ExecuteAsync: if the application stops before ExecuteAsync got to
        // run, it never runs at all, and the entries queued so far would be lost.
        var batch = new List<AuditLog>(_batchSize);

        while (queue.Reader.TryRead(out var log))
        {
            batch.Add(log);

            if (batch.Count == _batchSize)
            {
                await WriteAsync(batch);
                batch.Clear();
            }
        }

        if (batch.Count > 0)
        {
            await WriteAsync(batch);
        }
    }

    private async Task WriteAsync(IReadOnlyList<AuditLog> batch)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                dbContext.AuditLogs.AddRange(batch);
                await dbContext.SaveChangesAsync(CancellationToken.None);
                return;
            }
            catch (Exception exception) when (attempt < RetryDelays.Length)
            {
                logger.LogWarning(exception, "Writing {Count} audit log entries failed, retrying.", batch.Count);
                await Task.Delay(RetryDelays[attempt]);
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Writing {Count} audit log entries failed after {Attempts} attempts; entries: {Entries}",
                    batch.Count,
                    attempt + 1,
                    string.Join(" | ", batch.Select(l => $"{l.OccurredAt:O} {l.Action} {l.ActorId} {l.TargetId}")));
                return;
            }
        }
    }
}
