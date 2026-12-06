using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StudentSuerverys.Application.Auth.Commands.Login;
using StudentSuerverys.Application.Auth.Commands.Register;
using StudentSurveys.Core.Enums;
using StudentSurveys.Infrastructure.Persistence;

namespace StudentSurveys.IntegrationTests.TestSupport;

public sealed record TestUser(string Email, string Username, string Password, string Jmbag);

public static class ApiClient
{
    public const string Password = "secret1";

    public static TestUser NewUser()
    {
        var id = Guid.NewGuid().ToString("N")[..10];
        var jmbag = string.Concat(Random.Shared.GetItems("0123456789".ToCharArray(), 10));
        return new TestUser($"user.{id}@algebra.hr", $"user.{id}", Password, jmbag);
    }

    public static RegisterCommand RegisterCommand(TestUser user) =>
        new(user.Email, user.Username, user.Password, "Test", "User", user.Jmbag);

    public static async Task<TestUser> RegisterAsync(this HttpClient client, TestUser? user = null)
    {
        user ??= NewUser();
        var response = await client.PostAsJsonAsync("/api/auth/register", RegisterCommand(user));
        response.EnsureSuccessStatusCode();
        return user;
    }

    public static async Task<LoginResponse> LoginAsync(this HttpClient client, TestUser user)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginCommand(user.Email, user.Password));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<LoginResponse>())!;
    }

    public static async Task<(TestUser User, LoginResponse Tokens)> RegisterAndLoginAsync(this HttpClient client)
    {
        var user = await client.RegisterAsync();
        return (user, await client.LoginAsync(user));
    }

    public static HttpRequestMessage Get(string url, string? accessToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }
        return request;
    }

    public static HttpRequestMessage Put<TBody>(string url, TBody body, string? accessToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, url) { Content = JsonContent.Create(body) };
        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }
        return request;
    }

    public static async Task<(TestUser User, LoginResponse Tokens)> RegisterAdminAndLoginAsync(this HttpClient client, ApiFactory factory)
    {
        var admin = await client.RegisterAsync();
        await factory.ChangeRoleAsync(admin.Email, UserRole.Admin);
        return (admin, await client.LoginAsync(admin));
    }

    public static async Task<Guid> GetUserIdAsync(this ApiFactory factory, string email)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();
    }

    public static async Task ChangeRoleAsync(this ApiFactory factory, string email, UserRole role)
    {
        await factory.UpdateUserAsync(email, user => user.ChangeRole(role));
    }

    public static async Task UpdateUserAsync(this ApiFactory factory, string email, Action<StudentSurveys.Core.Entities.User> update)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == email);
        update(user);
        await db.SaveChangesAsync();
    }
}
