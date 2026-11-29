using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.OpenApi;
using StudentSurveys.Api;
using StudentSurveys.Api.Extensions;
using StudentSurveys.Infrastructure.Persistence;
using StudentSurveys.Infrastructure.Persistence.Seeding;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDiApi(builder.Configuration);

var app = builder.Build();


app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

if (app.Environment.IsDevelopment())
{
    await app.Services.ApplyMigrationsAsync();
    await app.Services.SeedDatabaseAsync();
}

app.UseExceptionHandler();

app.UseHttpsRedirection();

app.UseCors(CorsExtensions.FrontendCorsPolicy);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

await app.RunAsync();


// Exposed so integration tests can use WebApplicationFactory<Program>.
public partial class Program { }
