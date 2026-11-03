using OutsourceCrm.Api.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddPersistence();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();

// `migrate` applies migrations and exits; Aspire and the container entrypoint run it before the API starts.
if (args is ["migrate", ..])
{
    await app.MigrateDatabaseAsync();
    return;
}

app.UseExceptionHandler();
app.UseStatusCodePages();

// In a container the built React app sits in wwwroot and is served from the API's own origin.
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapOpenApi();
if (app.Environment.IsDevelopment())
{
    app.MapScalarApiReference();
}

app.MapDefaultEndpoints();

// Client-side routes fall back to the SPA; unknown /api paths stay 404 ProblemDetails.
app.MapFallbackToFile("{*path:regex(^(?!api/).*$)}", "index.html");

await app.RunAsync();

/// <summary>Entry point, public so integration tests can host it.</summary>
public partial class Program;
