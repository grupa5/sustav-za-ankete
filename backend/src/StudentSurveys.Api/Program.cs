using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.OpenApi;
using StudentSurveys.Api;
using StudentSurveys.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDiApi(builder.Configuration);

var app = builder.Build();


app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

if (app.Environment.IsDevelopment())
{
    await app.Services.ApplyMigrationsAsync();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

await app.RunAsync();


// Exposed so integration tests can use WebApplicationFactory<Program>.
public partial class Program { }
