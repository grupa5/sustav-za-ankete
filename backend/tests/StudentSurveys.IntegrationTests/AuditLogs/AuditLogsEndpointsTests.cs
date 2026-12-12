using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using StudentSuerverys.Application.AuditLogs;
using StudentSuerverys.Application.AuditLogs.Queries.GetAuditLogs;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Users.Commands.ChangeUserRole;
using StudentSurveys.Core.Enums;
using StudentSurveys.Infrastructure.Persistence;
using StudentSurveys.IntegrationTests.TestSupport;
using Xunit.Abstractions;

namespace StudentSurveys.IntegrationTests.AuditLogs;

[Collection(ApiCollection.Name)]
public class AuditLogsEndpointsTests(ApiFactory factory, ITestOutputHelper output)
{
    private const string Url = "/api/audit-logs";

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Admin_sees_the_role_change_with_a_readable_description()
    {
        var (admin, adminTokens) = await _client.RegisterAdminAndLoginAsync(factory);
        var student = await _client.RegisterAsync();
        var studentId = await factory.GetUserIdAsync(student.Email);
        var adminId = await factory.GetUserIdAsync(admin.Email);

        await _client.SendAsync(ApiClient.Put(
            $"/api/users/{studentId}/role", new ChangeUserRoleRequest("StudentAssociationMember"), adminTokens.AccessToken));

        var logs = await WaitForLogsAsync($"{Url}?userId={studentId}&action=UserRoleChanged", adminTokens.AccessToken, 1);

        var entry = Assert.Single(logs.Items);
        Assert.Equal(adminId, entry.ActorId);
        Assert.Equal("Test User", entry.ActorName);
        Assert.Equal(studentId, entry.TargetId);
        Assert.Equal("Promijenjena uloga korisnika: Student → Član studentske udruge.", entry.Description);
    }

    [Fact]
    public async Task Registration_and_login_appear_in_the_users_history()
    {
        var (admin, adminTokens) = await _client.RegisterAdminAndLoginAsync(factory);
        var (student, _) = await _client.RegisterAndLoginAsync();
        var studentId = await factory.GetUserIdAsync(student.Email);

        var logs = await WaitForLogsAsync($"{Url}?userId={studentId}", adminTokens.AccessToken, 2);

        Assert.Equal(["LoginSucceeded", "UserRegistered"], logs.Items.Select(i => i.Action));
    }

    [Fact]
    public async Task Student_cannot_view_the_audit_trail()
    {
        var (_, tokens) = await _client.RegisterAndLoginAsync();

        var response = await _client.SendAsync(ApiClient.Get(Url, tokens.AccessToken));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Association_member_cannot_view_the_audit_trail()
    {
        var (_, tokens) = await _client.RegisterMemberAndLoginAsync(factory);

        var response = await _client.SendAsync(ApiClient.Get(Url, tokens.AccessToken));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Without_token_returns_401()
    {
        var response = await _client.SendAsync(ApiClient.Get(Url, null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("?action=Hacked")]
    [InlineData("?pageSize=1000")]
    [InlineData("?from=2026-12-12T00:00:00Z&to=2026-12-11T00:00:00Z")]
    public async Task Invalid_filter_returns_400(string queryString)
    {
        var (_, tokens) = await _client.RegisterAdminAndLoginAsync(factory);

        var response = await _client.SendAsync(ApiClient.Get(Url + queryString, tokens.AccessToken));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("UPDATE audit_logs SET \"Description\" = 'izmijenjeno'")]
    [InlineData("DELETE FROM audit_logs")]
    [InlineData("TRUNCATE audit_logs")]
    public async Task Database_rejects_changing_or_deleting_entries(string sql)
    {
        var logger = factory.Services.GetRequiredService<IAuditLogger>();
        var marker = $"Nepromjenjiv {Guid.NewGuid():N}";
        await logger.LogAsync(new AuditEntry(AuditAction.LoginSucceeded, null, marker, null, "Uspješna prijava u sustav."));
        await WaitForCountAsync(marker, 1);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var exception = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlRawAsync(sql));

        Assert.Contains("append-only", exception.MessageText);
        Assert.Equal(1, await CountAsync(marker));
    }

    /// <summary>
    /// SCRUM-628: a burst of entries must not slow down requests. Recording only queues the entry, so even
    /// thousands of them take a few milliseconds of request time; the background writer saves them in batches.
    /// </summary>
    [Fact]
    public async Task Burst_of_entries_is_queued_quickly_and_fully_saved()
    {
        const int count = 5_000;
        var logger = factory.Services.GetRequiredService<IAuditLogger>();
        var marker = $"Opterećenje {Guid.NewGuid():N}";
        var process = Process.GetCurrentProcess();
        var cpuBefore = process.TotalProcessorTime;
        var stopwatch = Stopwatch.StartNew();

        for (var i = 0; i < count; i++)
        {
            await logger.LogAsync(new AuditEntry(AuditAction.LoginSucceeded, Guid.NewGuid(), marker, null, "Uspješna prijava u sustav."));
        }

        var queuedIn = stopwatch.Elapsed;
        await WaitForCountAsync(marker, count, TimeSpan.FromSeconds(60));
        var savedIn = stopwatch.Elapsed;
        process.Refresh();
        var cpuUsed = process.TotalProcessorTime - cpuBefore;

        output.WriteLine($"Queued {count} entries in {queuedIn.TotalMilliseconds:F0} ms " +
                         $"({queuedIn.TotalMicroseconds / count:F1} µs per entry).");
        output.WriteLine($"All saved after {savedIn.TotalMilliseconds:F0} ms, process CPU time {cpuUsed.TotalMilliseconds:F0} ms " +
                         $"(≈{cpuUsed / savedIn / Environment.ProcessorCount:P1} of the machine's CPU during the burst).");

        Assert.Equal(count, await CountAsync(marker));
        Assert.True(queuedIn < TimeSpan.FromSeconds(2), $"Queueing {count} entries took {queuedIn}.");
    }

    private async Task<GetAuditLogsResponse> WaitForLogsAsync(string url, string accessToken, int expected)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (true)
        {
            var response = await _client.SendAsync(ApiClient.Get(url, accessToken));
            response.EnsureSuccessStatusCode();
            var logs = (await response.Content.ReadFromJsonAsync<GetAuditLogsResponse>())!;
            if (logs.Items.Count >= expected || DateTime.UtcNow > deadline) return logs;
            await Task.Delay(50);
        }
    }

    private async Task WaitForCountAsync(string actorName, int expected, TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(10));
        while (await CountAsync(actorName) < expected && DateTime.UtcNow < deadline)
        {
            await Task.Delay(50);
        }
    }

    private async Task<int> CountAsync(string actorName)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.AuditLogs.CountAsync(l => l.ActorName == actorName);
    }
}
