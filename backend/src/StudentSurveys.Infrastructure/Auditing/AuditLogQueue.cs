using System.Threading.Channels;
using Microsoft.Extensions.Options;
using StudentSuerverys.Application.AuditLogs;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSurveys.Core.Entities;

namespace StudentSurveys.Infrastructure.Auditing;

/// <summary>
/// In-memory queue between the request that records an entry and <see cref="AuditLogWriter"/>, which saves it.
/// Recording costs one allocation and a channel write, so auditing adds next to nothing to request time (SCRUM-628).
/// </summary>
public sealed class AuditLogQueue : IAuditLogger
{
    private readonly Channel<AuditLog> _channel;
    private readonly TimeProvider _timeProvider;

    public AuditLogQueue(TimeProvider timeProvider, IOptions<AuditLogOptions> options)
    {
        _timeProvider = timeProvider;
        _channel = Channel.CreateBounded<AuditLog>(new BoundedChannelOptions(options.Value.QueueCapacity)
        {
            // The writer's loop and its final drain on shutdown may both read.
            SingleReader = false,
            FullMode = BoundedChannelFullMode.Wait,
        });
    }

    public ChannelReader<AuditLog> Reader => _channel.Reader;

    public ValueTask LogAsync(AuditEntry entry)
    {
        var log = AuditLog.Record(
            _timeProvider.GetUtcNow().UtcDateTime,
            entry.Action,
            entry.ActorId,
            entry.ActorName,
            entry.ActorEmail,
            entry.TargetId,
            entry.TargetName,
            entry.Description);

        return _channel.Writer.TryWrite(log) ? ValueTask.CompletedTask : _channel.Writer.WriteAsync(log);
    }
}
