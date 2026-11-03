var builder = DistributedApplication.CreateBuilder(args);

// Container and volume names carry the product prefix so they never collide with other local projects.
var postgres = builder.AddPostgres("postgres")
    .WithContainerName("outsourcecrm-postgres")
    .WithDataVolume("outsourcecrm-pgdata")
    .WithLifetime(ContainerLifetime.Persistent);

var database = postgres.AddDatabase("crm");

// The API binary with `migrate` applies migrations (and the demo seed) and exits;
// the API waits for it to complete so it never starts against an old schema.
var migrations = builder.AddProject<Projects.OutsourceCrm_Api>("migrations", launchProfileName: null)
    .WithArgs("migrate")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("Demo__Enabled", "true")
    .WithReference(database)
    .WaitFor(database);

// Local runs are demo runs: seeded fictional companies and one-click sign-in.
var api = builder.AddProject<Projects.OutsourceCrm_Api>("api")
    .WithEnvironment("Demo__Enabled", "true")
    .WithReference(database)
    .WaitForCompletion(migrations);

// Optional company SSO (ADR 0003). Off by default; turn it on with Authentik:Enabled=true (see README).
if (string.Equals(builder.Configuration["Authentik:Enabled"], "true", StringComparison.OrdinalIgnoreCase))
{
    AddAuthentik(builder, postgres, api);
}

builder.AddViteApp("web", "../web")
    .WithEndpoint("http", endpoint => endpoint.Port = 5173)
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();

/// <summary>
/// Authentik with its own database on the same PostgreSQL server, a blueprint that creates the OutsourceCRM
/// application and a demo SSO user, and the API pointed at it. Every container carries the product prefix.
/// </summary>
static void AddAuthentik(IDistributedApplicationBuilder builder, IResourceBuilder<PostgresServerResource> postgres, IResourceBuilder<ProjectResource> api)
{
    const string image = "ghcr.io/goauthentik/server";
    const string tag = "2025.10.1";
    var secret = builder.AddParameter("authentik-secret-key", secret: true);
    var adminPassword = builder.AddParameter("authentik-admin-password", secret: true);
    var database = postgres.AddDatabase("authentik");

    var redis = builder.AddContainer("authentik-redis", "redis", "7.4-alpine")
        .WithContainerName("outsourcecrm-authentik-redis");

    IResourceBuilder<ContainerResource> Authentik(string name, string command) => builder.AddContainer(name, image, tag)
        .WithContainerName($"outsourcecrm-{name}")
        .WithArgs(command)
        .WithEnvironment("AUTHENTIK_SECRET_KEY", secret)
        .WithEnvironment("AUTHENTIK_POSTGRESQL__HOST", "postgres")
        .WithEnvironment("AUTHENTIK_POSTGRESQL__NAME", "authentik")
        .WithEnvironment("AUTHENTIK_POSTGRESQL__USER", "postgres")
        .WithEnvironment("AUTHENTIK_POSTGRESQL__PASSWORD", postgres.Resource.PasswordParameter)
        .WithEnvironment("AUTHENTIK_REDIS__HOST", "authentik-redis")
        .WithEnvironment("AUTHENTIK_BOOTSTRAP_PASSWORD", adminPassword)
        .WithEnvironment("AUTHENTIK_BOOTSTRAP_EMAIL", "admin@outsourcecrm.local")
        .WithBindMount("authentik/blueprints", "/blueprints/outsourcecrm", isReadOnly: true)
        .WaitFor(database)
        .WaitFor(redis);

    var server = Authentik("authentik-server", "server").WithHttpEndpoint(port: 9000, targetPort: 9000, name: "http");
    Authentik("authentik-worker", "worker");

    // The blueprint registers this client and redirect URI; the API trusts tokens from that provider only.
    api.WithEnvironment("Authentik__Authority", "http://localhost:9000/application/o/outsourcecrm/")
        .WithEnvironment("Authentik__ClientId", "outsourcecrm")
        .WithEnvironment("Authentik__ClientSecret", "outsourcecrm-local-only")
        .WaitFor(server);
}
