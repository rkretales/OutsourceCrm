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

builder.AddViteApp("web", "../web")
    .WithEndpoint("http", endpoint => endpoint.Port = 5173)
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
