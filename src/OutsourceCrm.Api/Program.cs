using System.Text.Json.Serialization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using OutsourceCrm.Api.Features;
using OutsourceCrm.Api.Features.Demo;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddPersistence();
builder.AddAuth();
builder.AddSso();
builder.AddFeatures();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<UniqueViolationHandler>();
builder.Services.AddValidation();
builder.Services.AddOpenApi(options =>
    // Slices nest records simply named Request/Response; prefixing the slice name (InviteUserRequest) keeps
    // schema names unique. Records in *Endpoints files already carry distinct names.
    options.CreateSchemaReferenceId = type => type.Type.DeclaringType is { } slice && !slice.Name.EndsWith("Endpoints", StringComparison.Ordinal)
        ? $"{slice.Name}{type.Type.Name}"
        : OpenApiOptions.CreateDefaultSchemaReferenceId(type));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    // Numbers are numbers: the web default also accepts "12" for 12, which types every integer as string | number in OpenAPI.
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});

var app = builder.Build();

// `migrate` applies migrations (and the demo seed, in demo mode) and exits.
// Aspire and the container entrypoint run it before the API starts.
if (args is ["migrate", ..])
{
    await app.MigrateDatabaseAsync();
    if (app.Services.GetRequiredService<IOptions<DemoOptions>>().Value.Enabled)
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SeedAsync(CancellationToken.None);
    }

    return;
}

app.UseExceptionHandler();
app.UseStatusCodePages();

// In a container the built React app sits in wwwroot and is served from the API's own origin.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.UseApiAntiforgery();

app.MapOpenApi();
if (app.Environment.IsDevelopment())
{
    app.MapScalarApiReference();
}

app.MapDefaultEndpoints();
// Every API route needs a session, and resolves the caller's data scope before touching client data.
app.MapGroup("/api").RequireAuthorization().AddEndpointFilter<ResolveClientScopeFilter>().MapFeatures();

// Client-side routes fall back to the SPA; unknown /api paths stay 404 ProblemDetails.
app.MapFallbackToFile("{*path:regex(^(?!api/).*$)}", "index.html");

await app.RunAsync();

/// <summary>Entry point, public so integration tests can host it.</summary>
public partial class Program;
