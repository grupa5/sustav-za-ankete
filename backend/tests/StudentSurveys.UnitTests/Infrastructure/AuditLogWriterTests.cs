using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using StudentSuerverys.Application.AuditLogs;
using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;
using StudentSurveys.Infrastructure.Auditing;
using StudentSurveys.Infrastructure.Persistence;

namespace StudentSurveys.UnitTests.Infrastructure;

public sealed class AuditLogWriterTests : IAsyncDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly ServiceProvider _services;
    private readonly AuditLogQueue _queue;
    private readonly AuditLogWriter _writer;

    public AuditLogWriterTests()
    {
        var databaseName = Guid.NewGuid().ToString();
        _services = new ServiceCollection()
            .AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(databaseName))
            .BuildServiceProvider();

        var options = Options.Create(new AuditLogOptions { QueueCapacity = 100, BatchSize = 10 });
        _queue = new AuditLogQueue(new FakeTimeProvider(Now), options);
        _writer = new AuditLogWriter(_queue, _services.GetRequiredService<IServiceScopeFactory>(), options, NullLogger<AuditLogWriter>.Instance);
    }

    private static AuditEntry Entry(int i) =>
        new(AuditAction.LoginSucceeded, Guid.NewGuid(), $"Korisnik {i}", null, "Uspješna prijava u sustav.");

    private async Task<List<AuditLog>> SavedAsync()
    {
        using var scope = _services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().AuditLogs.ToListAsync();
    }

    [Fact]
    public async Task Queued_entries_are_saved_with_the_time_they_were_logged()
    {
        await _writer.StartAsync(CancellationToken.None);

        await _queue.LogAsync(Entry(1));

        var saved = await WaitForAsync(1);
        Assert.Equal(Now.UtcDateTime, Assert.Single(saved).OccurredAt);
        Assert.Equal("Korisnik 1", saved[0].ActorName);
    }

    [Fact]
    public async Task Many_entries_are_saved_in_batches()
    {
        await _writer.StartAsync(CancellationToken.None);

        for (var i = 0; i < 95; i++)
        {
            await _queue.LogAsync(Entry(i));
        }

        Assert.Equal(95, (await WaitForAsync(95)).Count);
    }

    [Fact]
    public async Task Entries_still_queued_on_shutdown_are_written()
    {
        for (var i = 0; i < 25; i++)
        {
            await _queue.LogAsync(Entry(i));
        }

        // Stopping right after starting: the writer has to drain the queue before it exits.
        await _writer.StartAsync(CancellationToken.None);
        await _writer.StopAsync(CancellationToken.None);

        Assert.Equal(25, (await SavedAsync()).Count);
    }

    [Fact]
    public async Task Saved_entries_cannot_be_changed_or_deleted()
    {
        await _writer.StartAsync(CancellationToken.None);
        await _queue.LogAsync(Entry(1));
        await WaitForAsync(1);

        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.AuditLogs.Remove(await db.AuditLogs.SingleAsync());

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    private async Task<List<AuditLog>> WaitForAsync(int count)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (true)
        {
            var saved = await SavedAsync();
            if (saved.Count >= count || DateTime.UtcNow > deadline) return saved;
            await Task.Delay(20);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _writer.StopAsync(CancellationToken.None);
        _writer.Dispose();
        await _services.DisposeAsync();
    }
}
